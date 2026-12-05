using Cramos.Commands;
using Microsoft.VisualBasic;

namespace Cramos
{
    public class Trader : Plan
    {

        public static string TAG = typeof(Trader).Name;
        //private HeartbeatClient heartbeat;
        private List<long> allowed;
        private PositionWatchdog watchdog;
        private StrategyManager sMng;

        public override bool created()
        {
            if (base.created() == false)
                return false;

           // this.assetWithness = new List<string>();
            this.watchdog = new PositionWatchdog(this.cramos, this);

            return true;
        }

        public override Run spawnRun()
        {
            var run = base.spawnRun();
            if (run == null)
                throw new Fail("Base Spawn fail");

            var assets = this.popAssets(this.data.context.isolation ? 1 : null);
            if (assets == null || assets.Count() == 0)
                throw new Fail("No assets found");


            return Run.spawn(this, assets.Select(x => x.fqsymbol).ToArray(), new Params()
            {
                start = Utils.roundToDay(Cramos.RealNow()),
                social = Cramos.get().config.socialEnabled,
                //   stop = this.data.context.stop ?? Utils.roundToDay(Cramos.RealNow()),
            });

            return run;
        }


        async public override Task<bool> executeRun(Run pRun)
        {
            if (await base.executeRun(pRun) == false)
                throw new Fail("Base fail");

            if (pRun.context.strategy == null || Strategy.classOrStrategyExists(pRun.context.strategy)==false)
                throw new Fail("No strategy to execute");

            this.cramos.setAccount(pRun.context.subaccount ?? Settings.DEFAULT_ACCOUNT_KEY);

            if (pRun.context.subaccount == null)
                Log.warning("TRADER", "!! WARNING !! Default account key (" + Settings.DEFAULT_ACCOUNT_KEY + ") is used for this strategy");
            else
                Log.info("TRADER", "Using Exchange subaccount (" + pRun.context.subaccount + ")");

            this.assets = await this.getAssetsFrom(pRun, Cramos.RealNow().Yesterday(), false);

            if (await this.mod<Exchanges>().start() == false)
                return false;

            if (await this.mod<Accounting>().start() == false)
                throw new Fail("Accounting start fail");

            if (await this.mod<Accounting>().Synchronize() == false)
                throw new Fail("Couldn't sync accounts during start");

            //------------------------------

            this.sMng = new StrategyManager();

            if (sMng.load(pRun.context) == false)
                throw new Fail("Couldn't load strategies");

            this.cramos.setAssets(Feed.Instance.getAssets());
            this.assets.enableWhitelisted();

            await this.mod<Exchanges>().prepareForStrategy(this.sMng.template);
             
            //---------------------------------

            if (await this.mod<Broker>().start() == false)
                throw new Fail("Broker start fail");
      
             if (this.mod<Accounting>().setBudget(this.sMng.quote, (Decimal)pRun.context.budget) == false)
                throw new Fail("Accounting budget failed");
             
            pRun.context.start = Cramos.RealNow();


            foreach (var exchange in this.cramos.mod<Exchanges>().getExchanges())
            {
                Log.info("TRADER", "Susbcribing order updates for exchange ("+exchange.Key+")");
                exchange.Value.setDetailedLogging(pRun.context.strategy);
                exchange.Value.subscribeToUpdates();                
            }

            var loadedAssets = await this.mod<AssetLoader>().loadAssets(this.cramos.getAssets(), pRun.context.ignorecoherence==false, null, pRun.context.ignorecoherence);

            var expectedAssets = this.cramos.getAssets().getSelected().Count();

            if (loadedAssets.Count() != expectedAssets)
                throw new Fail("Couldn't load enough assets, just found ("+loadedAssets.Count()+"/"+expectedAssets+")");
                
            if (this.validate() == false)
                throw new Fail("Couldn't validate assets, bailing out");

            this.allowed = this.assets.getSelected(Asset.FLAGS.ENABLED | Asset.FLAGS.SANE | Asset.FLAGS.WHITELISTED).ToIDs().ToList();

            //await this.mod<Exchanges>().resetExchangeAccount(this.assets);
                        
            await this.mod<Network>().setBuffering(false, true);
             
            foreach (var asset in this.assets.getSelected(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED | Asset.FLAGS.SANE))                            
                asset.setFlag(Asset.FLAGS.TRADING, true);

            Counters.reset();

            this.mod<Broker>().setSync(true);

            if (this.run.context.ignorecoherence == false)
            {
                this.watchdog.init();

                this.mod<Cron>().add(Cron.INTERVAL.FiveMinutes, audit, "TraderAudit");
            }
            //        this.cramos.setMute(false);


            Log.trace("TRADER", "Ready for (" + String.Join(", ", this.run.workitems) + ")");

            return true;
        }

    
        public List<Asset> getAllowed()
        {
            return this.assets.getSelected().Where(x => this.allowed.Contains(x.id)).ToList();
        }
     

        private void audit()
        {
            try
            {
                Counters.get().Exchanges = this.mod<Exchanges>().getExchanges().Count();

                foreach (var asset in this.assets.getSelected())
                {
                    if (asset.checkForCompleteness(asset.hasSocial() && this.run.context.social))
                    {
                        Log.audit("TRADER", "Trader (" + this.run.id + ") , completeness check on (" + asset.fqsymbol + ") passed");
                        Counters.get().HealthChecksPassed++;
                    }
                    else
                    {
                        Log.audit("TRADER", "Trader (" + this.run.id + "), completeness check FAIL on (" + asset.fqsymbol + ")");
                        Counters.get().HealthChecksFailed++;
                    }
                }

                if (this.watchdog.verify()==false)
                    Log.audit("TRADER", "Trader (" + this.run.id + ") failed position check audit");

            } catch (Exception e)
            {
                Log.audit("TRADER", "Trader (" + this.run.id + ") failed audit ("+e.Message+")");
            }
        }

        public override bool runProcessActivated(Run pRun)
        {

            if (base.runProcessActivated(pRun) == false)
                return false;

            return true;
        }

        public override bool runDatasetFinished(Run pRun)
        {
            if (base.runDatasetFinished(pRun) == false)
                return false;

            this.run.context.stop = Cramos.RealNow();
            //pRun.context.start = Cramos.Now();<

            this.db.upsert<Run>(this.run);

            reportProgress();

            this.cramos.exit(Exit.CODES.OK, "Trader run finished");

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

        public override bool planFinished(STATE pState, string pError = null)
        {
            // when count full
            if (base.planFinished(pState, pError) == false)
                return false;
            return true;
        }


        async public override Task<string> getDescription()
        {
            if (this.run != null && this.run.workitems != null)
                return "Trading (" + this.run.workitems.limit(25) + "), (" + this.run.workitems.Count() + "#) with strategy (" + this.run.context.strategy + ") on budget (" + this.run.context.budget + ")";
            else
                return "Trader";
        }
         
        public override bool receiveUpdate(iUpdate pUpdate)
        {


            if (pUpdate is AssetTypeUpdate) 
            {
                var update = (pUpdate as AssetTypeUpdate);
                if (this.allowed.Contains(update.asset.Value) == false)
                    return true;
            }

            if (base.receiveUpdate(pUpdate) == false)
                return false;

            if (pUpdate is PNLUpdate)
            {
                var update = pUpdate as PNLUpdate;
             /*   var asset = this.assets.get(update.asset.Value);

                if (asset != null && cramos.getAccount() == update.account)
                {
                   // Log.debug("POSITION", ">>> " + asset.symbol);
                    //Log.debug("TRADER", "Updated position for asset (" + asset.fqsymbol + ")");
                    //asset.setPosition(this.db.getPosition(asset));

                }
                */
            }

            if (pUpdate is MaterializedHistoryEnded && this.run != null)
            {
                // Close position?
                this.runDatasetFinished(this.run);
            }


            return true;
        }
     
        public override void reportProgress()
        {
 
            
            var synthesis = Report.reportOn(this.run, false);
            if (synthesis!=null)
                this.cramos.db.upsert<SynthesisReport>(synthesis);
                
            /*
            var analyzer = new PerformanceAnalyser();
            var report = analyzer.analyze(this.run.id, true);

            Report.Performance(analyzer.getReports().ToArray(), true);
            */

            var metadata = speedmeter.getSpeed(this.run.datapoints);
            if (metadata == null)
                return;

            if (Counters.get().PositionsLong>0 && Counters.get().PositionsShort>0)
                Log.info("TRADER", "Trader ["+this.run.id+"] with (" + metadata.Value.throughput.R(2) + " dp/s) had until now ("+Counters.get().PositionsLong + ") longs ("+Counters.get().PositionsShort+ ") shorts");
        }

        private bool validate()
        {
            var count = this.assets.getSelected(Asset.FLAGS.ENABLED | Asset.FLAGS.SANE | Asset.FLAGS.WHITELISTED).Count();

            Log.info("CRAMOS", "Validating (" + count + ") selected assets");

            foreach (var asset in this.assets.getSelected())
            {
                //asset.history.reportSize();
                
                if (asset.checkForCompleteness(asset.hasSocial() && this.run.context.social && Cramos.get().config.socialEnabled) && (this.run.context.realTrading || this.cramos.isTest()))
                {
                    Log.info("TRADER", "Asset (" + asset.fqsymbol + ") enabled for trading");
                    asset.setFlag(Asset.FLAGS.ENABLED, true);
                    //this.db.save(asset);
                }
                else
                {
                    Log.info("TRADER", "REALTRADING DISABLED for asset ("+asset.fqsymbol + ") for incompletness or trading explictly disabled");
                    //   this.mod<Decider>().setTradingEnabled(false);
                    asset.setFlag(Asset.FLAGS.ENABLED, false);
                }
            }

            if (this.assets.getSelected(Asset.FLAGS.ENABLED | Asset.FLAGS.SANE | Asset.FLAGS.WHITELISTED).Count() == 0)
            {
                Log.warning("TRADER", "No assets left after filtering on size, exiting");
                this.cramos.exit(Exit.CODES.NO_ASSETS, null, null, true);
            }

            return true;
        }

        public static Plan spawn(Params pParams = null)
        {
            return Plan.spawn<Trader>(new Params() { logging = true }.cloneAndMerge(pParams));
        }
    }
}
