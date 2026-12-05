using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{/*
    public abstract class DataEngine : Plan
    {
        public static string TAG = typeof(Pipeline).Name;


        protected bool operationsRunning;
        protected DateTimeOffset start;
        protected DateTimeOffset stop;
        protected long datapoints;

        protected LampLight lamp;
        protected SpoolIndexer indexer;
        protected Params parameters;
        protected bool exitIterator;

        public delegate void GrindOperation(Asset pAsset, Trade pCurrent, double? pPreviousPrice);


        public override bool created()
        {

            if (base.created() == false)
                return false;
      
         //   this.lamp = new LampLight();

            return true;
        }
        public void setStrategyParameters(Params pStrategyParameters)
        {
            this.parameters = pStrategyParameters;
        }



        public override Run spawnRun()
        {
            var run = base.spawnRun();
            if (run == null)
                throw new Fail("Base Spawn fail");

            if (this.data?.context?.start.HasValue == false)
                throw new Fail("No start date");

            var assets = this.popAssets(this.data.context.isolation ? 1 : null);

            if (assets == null || assets.Count() == 0)
                throw new Fail("No assets found");

            //var start = Utils.roundToDay(this.data.context.start ?? (assets.Min(x => x.lastboiled)));
            var start = Utils.roundToDay(Utils.Max(this.data.context.start, assets.Min(x=>x.minimum)));

            return Run.spawn(this, assets.Select(x => x.symbol).ToArray(), new Params()
            {
                start = start,
                stop = this.data.context.stop ?? Cramos.RealNow(),
            });

        }


        async public override Task<bool> executeRun(Run pRun)
        {

            this.exitOnFinished = true;

            if (await base.executeRun(pRun) == false)
                throw new Fail("Base fail");

            if (await this.mod<Accounting>().start() == false)
                throw new Fail("Accounting fail");

            if (await this.mod<Broker>().start() == false)
                throw new Fail("Broker start fail");

            if (this.mod<Accounting>().setBudget(pRun.context.budget) == false)
                throw new Fail("Accounting fail");

            start = pRun.context.start.Value;
            stop = pRun.context.stop.Value;

            var mode = pRun.context.getSourceMode();

            if ((stop - start).TotalDays == 0 || stop > Cramos.RealNow())
                new Fail("Invalid timeframe");


            this.assets = await this.getAssetsFrom(pRun, true, false);

            this.cramos.setAssets(this.assets);

            this.setRunProgress(0d, 0l);

            this.operationsRunning = true;

            this.indexer = new SpoolIndexer(this.assets.getList(true, true), false);

            return true;
        }

        private void reset()
        {

            if (this.db is SimulatedDB)
                (this.db as SimulatedDB).wipe();

            this.mod<Accounting>().setBudget(this.run.context.budget);
            this.mod<Accounting>().setSavings(0);

            foreach (var asset in this.assets.getList(true, false))
            {
                using (var c = crono.start("ModelAlloc"))
                {
                    var pad = this.mod<Decider>().initStrategy(asset, this.parameters);

                  //  var models = this.assets.getModelsFor(asset);

                    pad.strategy.parameters = this.parameters;
                   models.Add(pad.strategy);

                    foreach (var model in models)
                        model.reset(this.parameters);

                    Log.info("GRINDER", "Model allocation time (" + c.getPrettyRuntime() + ")");
                }

                this.indexer.reset();
                this.indexer.findStart(this.start);
            }

            GC.Collect();
        }


        protected virtual bool runIteration(GrindOperation pCallback)
        {
            using (crono.start("RunIteration"))
            {
                datapoints = 0;
                var localDataPoints = 0;
                Asset asset = null;
                Trade current = null;
                exitIterator = false;
                double? previousPrice = null;
                double nextPrice = Double.NaN;

                this.reset();

                while (((asset, current) = indexer.getTrade()) != (null, null) && exitIterator == false)
                {
                    this.cramos.clock.setVirtualClockTo(current.datetime);

                    previousPrice = asset.price;
                    asset.price = current.price;

                    pCallback(asset, current, previousPrice.Value);

                    asset.history.trades.incFollowIndex();
                    datapoints++;
                    localDataPoints++;

                    if (datapoints % 500 == 0)
                    { // TODO progress is not good
                        this.setRunProgress(current.datetime, localDataPoints);
                        localDataPoints = 0;
                    }
                }

                if (exitIterator == false)
                    this.setRunProgress(1, localDataPoints);
            }

            return true;
        }

        public void breakOperations()
        {
            this.exitIterator = true;
        }


        protected virtual bool loadFor(Run pRun, Func<bool> pCallback, Cramos.HISTORY_POLICY pPolicy)
        {
           this.cramos.setHistoryPolicy(pPolicy);

            var start = this.start;
            var loader = new DatasetLoader();
            var haveData = false;

            Task loadTask = null;
            Thread loaderThread = null;

            indexer.findStart(this.start);

            do
            {
                loaderThread = new Thread(() =>
                {
                    haveData = loader.execute(this.assets, (loader.lastLoaded ?? start).AddDays(1), this.stop);
                });

                loaderThread.Start();

                pCallback();

                loaderThread.Join();

            } while (haveData);

            foreach (var asset in this.assets.getList(true, false))
                asset.history.syncDataBuffers();

            Bus.notify(new MaterializedHistoryEnded(Cramos.Now()));
    
            return true;
        }


     

        public override bool runProcessActivated(Run pRun)
        {

            if (base.runProcessActivated(pRun) == false)
                return false;

            this.mod<DBMS>().reset(x => { return new SimulatedDB(this.cramos, true, x); });

            return true;
        }

        public override bool runDatasetFinished(Run pRun)
        {
            if (base.runDatasetFinished(pRun) == false)
                return false;

            if (this.exitOnFinished)
                this.cramos.exit(Exit.CODES.OK, "DataEngine run finished");

            return true;
        }

        public override bool runProcessEnding(Run pRun)
        {
            if (base.runProcessEnding(pRun) == false)
                return false;

            //await this.analyzeRun();

            return true;
        }

        public override bool runFinished(Run pRun)
        {
            if (base.runFinished(pRun) == false)
                return false;

            return true;
        }

        public override void reportProgress()
        {
            base.reportProgress();

        }

        public override bool planFinished(STATE pState, string pError = null)
        {
            if (base.planFinished(pState, pError) == false)
                return false;

            return true;
        }
        
        async public override Task<string> getDescription()
        {
            throw new Exception("Not implemented");
        }

        public override bool receiveUpdate(iUpdate pUpdate)
        {
            if (base.receiveUpdate(pUpdate) == false)
                return false;

            if (pUpdate is MaterializedHistoryEnded && this.run != null)
            {
                this.runDatasetFinished(this.run);
            }

            return true;
        }    
    }*/
}
