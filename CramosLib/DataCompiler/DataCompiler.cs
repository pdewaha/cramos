using MessagePack;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class DataCompiler
    {
        private Cramos cramos;
        public Dictionary<string, string> errors;
        public long lastDataPointCount;

        private Storage storage => this.cramos.mod<Storage>();

        public DataCompiler(Cramos pCramos)
        {
            this.cramos = pCramos;
            this.errors = new Dictionary<string, string>();
        }

        public Cramos getCramos()
        {
            return this.cramos;
        }

        public bool noteError(string pObject, string pDiagnose)
        {
            this.errors.Add(pObject, pDiagnose);
            return false;
        }

        public Dictionary<string, string> getErrors()
        {
            return this.errors;
        } 
        async public Task<int> check(Asset pAsset, DateTimeOffset pStartDay, DateTimeOffset pStopDay, bool pReCheck, bool pAutoRepair, Action<DateTimeOffset, long> pProgressCB = null)
        {
            var count = 0;
            var totalDatapoints = 0l;

            var sources = new List<DataSource>() { new TradeSource(this) , new SanSource(this), new CandleSource(this), new OBSource(this) };
            foreach (var source in sources)
                source.reset();

            var start = evalStart(pAsset, Utils.roundToDay(pStartDay), pReCheck);

            if (pReCheck)
                start = Utils.Max(pAsset.minimum, start).Value;

            var initialStart= this.storage.findFirstDataset(pAsset, typeof(TradeSource));

            Log.info("COMPILER", "Checking (" + pAsset.symbol + ") from (" + start.R() + ") up to ("+pStopDay.R()+")");


            do
            {
                Log.info("COMPILER", "Checking and Analyzing (" + pAsset.symbol + ") from (" + start.R() + ")");


                try
                {
                    foreach (var source in sources)
                    {
                        var dataset = pAsset.symbol + " " + start.R() + " " + source.GetType().Name;

                        if (this.storage.datasetExists(pAsset, start, source.GetType()) == false)
                        {
                            if (source is SanSource || source is OBSource)
                                continue;

                            this.noteError(dataset, "Dataset Not found for (" + start + "), (" + start.Ago() + ") ago");
                            return count;
                        }

                        var datafile = this.storage.getDataFileFor(pAsset, start, source.GetType());
                        if (datafile == null)
                        {
                            this.noteError(dataset, "Dataset deserialization error (" + start + "), (" + start.Ago() + ") ago");
                            return count;
                        }

                        var error = source.checkError(pAsset, datafile, start, initialStart);
                        if (error != null)
                        {
                            this.noteError(dataset, error);
                            return count;
                        }

                        this.lastDataPointCount = (datafile.candles?.Count() ?? 0) + (datafile.trades?.Count() ?? 0) + (datafile.santiment?.Count() ?? 0) + (datafile.tradebuffer?.Count() ?? 0);

                        totalDatapoints += this.lastDataPointCount;

                        if (pProgressCB != null)
                            pProgressCB(start, this.lastDataPointCount);
                    }
                }
                finally
                {
                    if (this.errors.Count()>0 && pAutoRepair)
                    {
                        Log.info("COMPILER", "Auto repairing (" + pAsset.symbol + ") at (" + start + ") day (" + start.Ago() + ") due to reason (" + (this.errors.Last().Value) + ")");

                        Import.spawn(new Params() {  workitems= new string[] { pAsset.symbol}, start=(start.AddDays(-1)), refresh=true, label="Repair_"+pAsset.symbol }).start();
                    }
                }
                start = start.AddDays(1);

                count++;

            } while (start < pStopDay);

            Log.info("DATACOMPILER", "Check done for (" + pAsset.symbol + ") with (" + count + ") days with (" + totalDatapoints.R() + ") datapoints");

            return count;
        }

        private DateTimeOffset evalStart(Asset pAsset, DateTimeOffset pStart, bool pForceBeginningOfSeries=false)
        {
            var beginning = this.storage.findFirstDataset(pAsset, typeof(TradeSource));
            if (beginning.HasValue==false)
                throw new Fail("Couldn't find any datasets for (" + pAsset.symbol + ")");

            if (pForceBeginningOfSeries)
                return beginning.Value;

            return Utils.Max(pStart, beginning.Value).Value;
        }

        async public Task<int> compile(Asset pAsset, DateTimeOffset pStart, DateTimeOffset pStop, bool pReBuild, Action<DateTimeOffset, long> pProgressCB = null)
        {


            Asset asset = null;
            var source = new CandleSource(this);            
            double? datapointCount = null;
            var modifications = 0;
            var forceCompilationChainEffect = false;

            var start = evalStart(pAsset, pStart, pReBuild);

            if (pReBuild)
                start = Utils.Max(pAsset.minimum, start).Value;

            Log.info("COMPILER", "Compiling data for (" + pAsset.symbol + ") starting at (" + start + ")");

            //   Log.info("DATACOMPILER", "Compiling for (" + pAsset.symbol + ") starts at (" + start.ToString("dd/MM/yy") + ")");

            //this.cramos.mod<Logger>().setLogLevel(Microsoft.Extensions.Logging.LogLevel.Debug);

            do
            {

                var compilationExists = this.storage.datasetExists(pAsset, start, typeof(CandleSource));
                var execute = pReBuild || forceCompilationChainEffect || compilationExists == false;
                execute = execute || this.storage.getDataSetModificationDate(pAsset, start, typeof(CandleSource)) < this.storage.getDataSetModificationDate(pAsset, start, typeof(TradeSource)); 
                execute = execute || this.storage.getDataSetModificationDate(pAsset, start, typeof(CandleSource)) < this.storage.getDataSetModificationDate(pAsset, start, typeof(OBSource));

                if (execute)
                {
          
                    if (asset == null)
                    {
                        asset = pAsset.load(start.Yesterday());
                        if (asset == null)
                            throw new Fail("Couldn't load asset for (" + pAsset.symbol + ")");

                        forceCompilationChainEffect = true;
                    }

                    Log.info("DATACOMPILER", "Compiling final dataset (" + pAsset.symbol + ") at (" + start.R() + ")");

                    DataFile datafile = null;

                    using (var c = crono.start("CandleSource"))
                    {
                        datafile = await source.compile(pAsset, start.Today());
                    }


                    lastDataPointCount = 0;

                    if (datafile != null)
                    {

                        var incompleteCount = datafile.tradebuffer.getUncomputedCount();
                        if (incompleteCount != 0)
                        {
                            var halt = true;
                        }

                        using (var c = crono.start("CompilationSave"))
                        {
                            if (datafile.tradebuffer != null)
                            {
                                lastDataPointCount = (long)(datapointCount ?? 0) + datafile.tradebuffer.Count();
                                modifications++;
                                this.storage.saveFile(pAsset, start, typeof(CandleSource), datafile);
                            }                            
                        }
                    }                     
                } else
                    Log.info("DATACOMPILER", "Compilation not needed for (" + pAsset.symbol + ") at (" + start.R() + ")");

                start = start.AddDays(1);

                if (pProgressCB != null)
                    pProgressCB(start, this.lastDataPointCount);

  
            } while (start < pStop);

            Log.info("DATACOMPILER", "Compilation for asset (" + pAsset.symbol + ") compiling ("+modifications+") datasets with minimum (" + (pAsset.minimum.ToString() ?? "NONE") + ") and maximum (" + (pAsset.maximum.ToString() ?? "NONE") + ")");

            return modifications;
        }

        async public Task<int> import(Asset pAsset, DateTimeOffset pStartDay, DateTimeOffset pStopDay, bool pSocial, bool pRefresh, Action<DateTimeOffset, long> pProgressCB = null)
        {
            Log.info("COMPILER", "Compiling data for (" + pAsset.symbol + ") from (" + pStartDay + ") to (" + pStopDay + ")");
            int imports = 0;

            if (pAsset == null)
                throw new Fail("Couldn't load asset for (" + pAsset.symbol + ")");

            if (pAsset.minimum.HasValue == false || pAsset.maximum.HasValue == false)
                throw new Fail("Asset ("+pAsset.symbol+") has no boundaries (min, max)");

            var sources = new List<DataSource>() { new TradeSource(this), new OBSource(this) };

            if (pSocial)
                sources.Add(new SanSource(this));

            foreach (var source in sources)
            {
                var start = Utils.Max(Utils.roundToDay(pStartDay), pAsset.minimum.Value).Value; // source.findStart()
                do
                {
                    imports += await this.importSegment(source, pAsset, start, pRefresh);

                    start = start.AddDays(1);

                    if (pProgressCB != null)
                        pProgressCB(start, this.lastDataPointCount);


                } while (start < pStopDay);
            } 

            
            Log.info("DATACOMPILER", "Imported asset (" + pAsset.symbol + ") on trades and social");
            
            return imports;
        }

        async private Task<int> importSegment(DataSource pSource, Asset pAsset, DateTimeOffset pDay, bool pRefresh)
        {            

            var modified = false;
            long? datapointCount = null;

            if (pRefresh || this.storage.datasetExists(pAsset, pDay, pSource.GetType()) == false)
            {
                using (crono.start(pSource.GetType().Name))
                {
                    var day = Utils.roundToDay(pDay);

                    if (pSource.isAvailable(day))
                    {
                        var datafile = await pSource.compile(pAsset, day);

                        if (datafile == null /*|| datafile.isEmpty()*/)
                        {
                            Log.info("COMPILER", "Failed on segment (" + pSource.GetType().Name + ") for (" + pAsset.symbol + ") at(" + day + "), retrying..");
                            datafile = await pSource.compile(pAsset, day);
                        }

                        if (datafile == null /*|| datafile.isEmpty()*/)
                            throw new Exception("Couldn't import segment on (" + pSource.GetType().Name + ") for (" + pAsset.symbol + ") at (" + day + ")");

                        modified = true;

                        if (datapointCount.HasValue == false && (datafile.trades != null || datafile.tradebuffer != null))
                            datapointCount = (datafile.trades?.Count() ?? 0) + (datafile.tradebuffer?.Count() ?? 0);

                        this.storage.saveFile(pAsset, pDay, pSource.GetType(), datafile);
                    }
                }
            }                        

            this.lastDataPointCount = datapointCount ?? 0;

            if (modified)
            {
                Log.info("COMPILER", "Compiled ("+pSource.GetType().Name+") for (" + pAsset.symbol + ") at day (" + pDay.Date.ToString("dd/MM/yy") + ") (" +  pDay.Ago() + " days)");
                return 1;
            }
            
            Log.info("DATACOMPILER", "Dataset [" + pSource.GetType().Name + "] (" + pAsset.symbol + ") for (" + pDay.ToString("dd/MM/yyyy") + ") is up to date");
            
            return 0;
        }
    }
}
