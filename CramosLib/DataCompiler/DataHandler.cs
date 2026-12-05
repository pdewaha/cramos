using CryptoExchange.Net;
using Microsoft.CodeAnalysis.FlowAnalysis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Util;
using Terminal.Gui;
using static Cramos.Candles;
using static Microsoft.FSharp.Core.ByRefKinds;

namespace Cramos
{
    abstract public class DataHandler
    {

        protected Cramos cramos;

        protected Dictionary<string, string> errors;
        protected Storage storage => this.cramos.mod<Storage>();
        protected TardisAPI api => this.cramos.mod<Relay>().getAPI();

        protected DateTimeOffset? latest;
        protected Asset asset;
        protected Speed speedmeter;

        protected Action<double, long> progress;
        public DataHandler(Cramos pCramos, Asset pAsset, Action<double, long> pProgressCB = null)
        {
            this.cramos = pCramos;
            this.errors = new Dictionary<string, string>();
            this.asset = pAsset;
            this.progress = pProgressCB;
            this.speedmeter = new Speed();
        }


        public Cramos getCramos()
        {
            return this.cramos;
        }

        abstract public Task<bool> request(DateTimeOffset? pStop, DateTimeOffset? pStart, bool pForceRefresh = false);

        protected DateTimeOffset getStop(DateTimeOffset? pSpecified)
        {
            int shift = Cramos.RealNow().Hour > Settings.TARDIS_CSV_LATENCY_IN_HR ? -1 : -2;
            var limit = (DateTimeOffset?)Utils.roundToDay(Cramos.RealNow()).AddDays(shift);

            return Utils.Min(pSpecified, limit).Value;
        }

        /*

        async public Task<bool> loadLatest(DateTimeOffset pDay)
        {
            //var datafile = this.storage.findMostRecent(this.asset, typeof(DataFile));
            var snapshot = this.storage.findMostRecent(this.asset, typeof(Snapshot));

            if (snapshot.HasValue)
            {
                this.latest = Utils.Min(pDay, snapshot);
                this.asset = this.asset.load(this.latest);
            }

            if (this.latest.HasValue == false)
                this.latest = Cramos.RealNow().AddDays(-Settings.MAX_DATASET_DEPTH);

            return true;
        }

        async public Task<bool> loadEarliest(DateTimeOffset pDay)
        {
            var snapshot = this.storage.findFirstDataset(this.asset, typeof(Snapshot));

            if (snapshot.HasValue)
            {
                this.latest = Utils.Min(pDay, snapshot);
                this.asset = this.cramos.mod<AssetLoader>().loadAsset(this.asset.id, this.latest, this.asset);
            }

            this.latest = this.storage.findFirstDataset(this.asset, typeof(DataFile));

            if (this.latest.HasValue == false)
                this.latest = Cramos.RealNow().AddDays(-Settings.MAX_DATASET_DEPTH);

            return true;
        }
        */
        protected void logProgress(DateTimeOffset pStart, DateTimeOffset pCurrent, List<EXU> pEXUS)
        {
            var advance = (double)(pCurrent - pStart).TotalDays / (double)(Cramos.RealNow() - pStart).TotalDays;

            var items = pEXUS == null ? 0 : pEXUS.Count;

            this.progress(advance, items);

            var meter = this.speedmeter.getSpeed(items, true);

            var dps = meter.HasValue ? meter.Value.throughput.R(0) : "0";

            Log.info("COMPILER", "Finished day (" + pCurrent.R(false) + ") for (" + this.asset.fqsymbol + "), now at (" + (100 * advance).R(2) + "%) with (" + dps + "dps)");

        }

        public void setCompilationSuccessForSnapshot(DateTimeOffset pDay)
        {
            this.asset.snapshot = pDay;

            Cramos.get().db.execute("UPDATE asset set snapshot=@date WHERE id=@id", new { id = this.asset.id, date = pDay });

            if (this.asset.rawAsset != null)
            {
                this.asset.rawAsset.errors = null;
                this.asset.rawAsset.snapshot = pDay;
                this.asset.rawAsset.state = RawAsset.STATE.OK;

                Cramos.get().db.upsert(this.asset.rawAsset);
            }

        }

        async protected Task<bool> build(DateTimeOffset pDay, List<EXU> pEXUS)
        {/*
            if (pDay.Month==3 && pDay.Day == 18)
            {
                var H = true;
            }*/
            Log.debug("COMPILER", "Building history for (" + this.asset.fqsymbol + ") and (" + pDay.R() + ")");

            var builder = new HistoryBuilder(this.asset, pDay);

            var asset = await builder.execute(pEXUS);
            if (asset == null)
                return this.noteError(this.asset.fqsymbol, "Couldn't build..");

            this.asset.snapshot = Utils.roundToDay(pDay);

            return true;
        }

         
        async public Task<bool> materialize(DateTimeOffset pDay, List<EXU> pExus)
        {

            Log.debug("COMPILER", "Generating snapshot for (" + this.asset.fqsymbol + ") and (" + pDay.R() + ")");

            DataFile datafile = null;

            if (pExus != null)
            {
                datafile = new DataFile(this.asset, pDay);
                datafile.sequence = Utils.generateSequenceBase(pDay, false);
                datafile.exus = pExus==null ? new List<EXU>() : pExus;
                datafile.minimum = pExus==null ? pDay : pExus.First().serverDateTime;
                datafile.maximum = pExus==null ? pDay : pExus.Last().serverDateTime;
            }

            var len1 = asset.instrumentMng.stitched.daily.Count();
            var tmp1 = asset.instrumentMng.stitched.daily.ToArray();

            this.asset.instrumentMng.handleDayChange(Utils.FloorToMidnightUtc(pDay.AddDays(1).ToNanos()));

            var len2 = asset.instrumentMng.stitched.daily.Count();
            var tmp2 = asset.instrumentMng.stitched.daily.ToArray();

            var snapshot = new Snapshot(this.asset, pDay);

            for (int i = 0; i < tmp2.Length; i++)
                Log.console(tmp2[i].ToString());

            snapshot.sequence = Utils.generateSequenceBase(pDay, false);
            snapshot.iMng = this.asset.instrumentMng;          
            snapshot.iMng.hashmap = snapshot.iMng.hashmap.Where(x => x.Value.expiration.AddDays(32) > pDay).ToDictionary(x => x.Key, v => v.Value);

           // snapshot.iMng.dumpMetrics();

            if (datafile != null && this.storage.saveFileDatafile(this.asset, pDay, datafile) == false)
                return this.noteError(this.asset.fqsymbol, "Couldn't save datafile for (" + pDay.ToString() + ")");

            if (snapshot.validate() == false)
                return this.noteError(this.asset.fqsymbol, "Couldn't validate snapshot file for (" + pDay.ToString() + ")");

            if (this.storage.saveFileSnapshot(this.asset, pDay, snapshot) == false)
                return this.noteError(this.asset.fqsymbol, "Couldn't save snapshot for (" + pDay.ToString() + ")");

            //Log.debug("COMPILER", "Snapshot sizes report: OB ASKS ("+snapshot.orderbook.asks.Count()+"), OB BIDS ("+snapshot.orderbook.bids.Count()+")");
/*
            foreach (var i in snapshot.data)
                foreach (var m in i.metrics)
                    Log.debug("COMPILER", "Snapshot for instrument (" + i.instrument + ") sizes report: Metric (" + m.Key + ") datapoints (" + m.Value.Count() + ")");
*/
            return true;
        }



        public bool noteError(string pObject, string pDiagnose)
        {

            this.errors[pObject] = pDiagnose;
            Log.error("COMPILER", pObject + "> " + pDiagnose);

            return false;
        }

        public Dictionary<string, string> getErrors()
        {
            return this.errors;
        }


        public string checkError(Asset pAsset, DataFile pFile, Snapshot pSnap, DateTimeOffset pDate, DateTimeOffset? pSeriesStart)
        {
            //var strictActive = pSeriesStart.HasValue && pDate > pSeriesStart.Value || Utils.fromUnix(pAsset.getMinIndex())<=pDate;

            var previous = this.cramos.mod<Storage>().getSnapshotFor(pAsset, pDate.AddDays(-1));
            var strictActive = previous != null;

            var ago = pDate.Ago();

            if (pFile != null)
            {
                var r = pFile.check();
                if (r != null)
                    return r;
            }


            return null;
        }
    }

}
