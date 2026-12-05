using CryptoExchange.Net;
using Microsoft.CodeAnalysis.FlowAnalysis;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Util;

namespace Cramos
{
    public class Compiler : DataHandler
    {      
        private DateTimeOffset? latest;
      
        private List<EXU> exus;
        private RawOB orderbook;

        public Compiler(Cramos pCramos, Asset pAsset, Action<double, long> pProgressCB = null) : base(pCramos, pAsset, pProgressCB)
        {
        }

        private DateTimeOffset? findStartingPoint(DateTimeOffset? pStart, bool pForceRefresh)
        {
            if (pForceRefresh == false)
            {
                //                 return Utils.Max(pStart, Cramos.RealNow().AddDays(-Settings.MAX_DATASET_DEPTH));

                var snapshot = this.storage.findMostRecent(this.asset, typeof(Snapshot).Name);
                if (snapshot.HasValue)
                {
                    Log.info("COMPILER", "Starting point found at snapshot (" + snapshot.Value.R() + ") + 1");
                    this.asset = this.asset.load(snapshot);
                    return Utils.Max(pStart, snapshot.Value.AddDays(1));
                }

                this.asset.instrumentMng.Clear();

                var datafile = this.storage.findFirstDataset(this.asset, typeof(DataFile).Name);
                if (datafile.HasValue)
                {
                    Log.info("COMPILER", "Starting point found at datafile (" + datafile.Value.R() + ")");
                    return Utils.Max(pStart, datafile.Value);
                }
            }
             
            var final = Repo.findOldest(RawAsset.from(this.asset));

            if (pStart.HasValue == false)
                final = Utils.Max(pStart, final);// final = Utils.Max(pStart, Cramos.RealNow().AddDays(-Settings.MAX_DATASET_DEPTH));

            Log.info("COMPILER", "Starting point fallback to (" + final.Value + ")");

            return final;
        }

        override async public Task<bool> request(DateTimeOffset? pStop, DateTimeOffset? pStart, bool pForceRefresh=false)
        {


            using (crono.start("StartingPoint"))
                this.latest = this.findStartingPoint(pStart, pForceRefresh); 
 
            var start = this.latest.Value;//Utils.Max(this.latest ?? pStart, pStart).Value; //(this.latest.HasValue ? this.latest.Value : pDepth);

            Log.info("COMPILER", "For (" + this.asset.fqsymbol + ") Requested at (" + pStart.R() + ") but starting (" + start.R() + ")");

            while (this.latest.HasValue == false || this.latest <= this.getStop(pStop))
            {
                try
                {
                    var focus = this.latest.Value;

                    var needDataFile = (pForceRefresh || this.storage.datasetExists(this.asset, focus, typeof(DataFile).Name) == false);
                    var needSnapshot = (needDataFile || pForceRefresh || this.storage.datasetExists(this.asset, focus, typeof(Snapshot).Name) == false);

                    if (needDataFile || needSnapshot)
                    {

                        if (needDataFile)
                        {
                            using (crono.start("CompilerSynching"))
                            {
                                if (await this.synchronize(focus) == false)
                                    return false;
                            }
                        }
                        else

                        {
                            var datafile = this.storage.getDataFileFor(this.asset, focus, Feed.ALL);
                            this.exus = datafile.exus;
                        }

                        using (crono.start("CompilerBuilding"))
                        {
                            if (exus != null)
                            {
                                if (await this.build(focus, this.exus) == false)
                                    return false;
                            }
                        }


                        using (crono.start("CompilerMaterialization"))
                        {
                            if (await this.materialize(focus, needDataFile ? this.exus : null) == false)
                                return false;
                        }


                        asset.updated = Cramos.RealNow();
                        this.cramos.db.save(asset);
                    }

                    this.latest = this.latest.Value.AddDays(1);

                    this.logProgress(start, focus, this.exus);

                } catch (Exception e)
                {
                    this.noteError(this.asset.fqsymbol, "Had exception (" + e.Message + ")");
                    return false;
                }
 
            }

            Log.info("COMPILER", "Finished import for (" + this.asset.fqsymbol + ")");

            return true;
        } 

        async public Task<bool> synchronize(DateTimeOffset pDay)
        {
            
            var pump = new Pump(this.cramos, this.asset, this);

            using (var c = crono.start("Pump"))
            {
                this.exus = await pump.execute(pDay, Utils.generateSequenceBase(pDay, true));

                if (this.exus == null)
                    Log.info("Pumper", "Couldn't pump history for (" + pDay.R(false) + ")");

                this.setCompilationSuccessForSnapshot(Utils.roundToDay(pDay));
                 
                Log.console("Pump execution took: " + c.getPrettyRuntime());
            }

            if (this.exus == null)
                return true;

            var error = this.exus.findError();

            if (error != null)
                return this.noteError(this.asset.fqsymbol, error);
            
            return true;
        }                   
    }
}
