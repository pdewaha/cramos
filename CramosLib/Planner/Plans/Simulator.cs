using CryptoExchange.Net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.AccessControl;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Operations.Activation;

namespace Cramos
{
    public class Simulator : SlavePlan
    {
        public static string TAG = typeof(Simulator).Name;

        private Dictionary<ExchangeClient.EXCHANGE, ExchangeClient> exchanges;
        private StrategyManager sMng;
        private bool simulationFinished;
        public override bool created()
        {

            if (base.created() == false)
                return false;

            this.exchanges = SimExchangeClient.spawnExchanges();
            this.cramos.mod<Exchanges>().setExchanges(exchanges);

            if (this.cramos.mod<Accounting>().start().GetAwaiter().GetResult() == false)
                throw new Fail("Accounting start fail");

            return true;
        }


        public override Run spawnRun()
        {
            var run = base.spawnRun();

            if (run == null)
                throw new Fail("Base Spawn fail");
/*
            if (this.data?.context?.strategy == null || this.data.context.isStrategyWorkable() == false)
                throw new Fail("No valid simulation strategy");

            if (Utils.classExists<UniqueAssetStrategy>(this.data.context.strategy) == false)
                throw new Fail("Strategy logic not found");
*/
            var assets = this.popAssets();

            if (assets == null)
                throw new Fail("No assets found");

            return Run.spawn(this, assets.ToSymbols(), new Params()
            {
            });
        }

        async public override Task<bool> executeRun(Run pRun)
        {

            if (await base.executeRun(pRun) == false)
                throw new Fail("Base run failed");

            /*if (pRun.context.strategy == null || Utils.classExists<UniqueAssetStrategy>(pRun.context.strategy)==false)
                throw new Fail("No strategy to execute");*/

            if (pRun.context.strategy == null || Strategy.classOrStrategyExists(pRun.context.strategy) == false)
                throw new Fail("No strategy to execute");

            this.cramos.setAccount(pRun.context.strategy);

            if (await this.cramos.mod<Broker>().start() == false)
                throw new Fail("Broker fail");

            if (Cramos.isVisualStudio())
                this.cramos.setMute(false);

            if (pRun.context.debug)
            {
                foreach (var item in this.exchanges.Values)
                    item.setDetailedLogging(pRun.context.strategy);
            }

            this.run.datapoints = 0;
            this.run.finished = null;

            /*
            if (this.mod<Accounting>().setBudget((decimal)pRun.context.budget) == false) t
                throw new Fail("Accounting fail");*/

            this.cramos.clock.enable();


            if (pRun.context.start.HasValue == false)
                pRun.context.start = Cramos.RealNow().Yesterday();
             
            if (await this.assets.loadAssets(pRun.context.start.Value.Yesterday(), true) == false)
                throw new Fail("Couldn't load all assets");
        
            var workitems = this.assets.getSelected(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED);

            this.sMng = new StrategyManager();

            if (sMng.load(pRun.context) == false)
                throw new Fail("Couldn't load strategies");

            this.cramos.setAssets(Feed.Instance.getAssets());

            foreach (var item in this.cramos.getAssets().getSelected())
                item.setFlag(Asset.FLAGS.TRADING, true);

            this.mod<Accounting>().wipeAccounts();
            this.mod<Accounting>().setAccounts(SimulatedAccounts.get(pRun.context.budget, pRun.context.leverage.Value));
             
            // this.mod<Network>().addFirewall(new List<Type> { typeof(AssetTypeUpdate) });
            
            // Disable exchange synching on orders.
            this.mod<Broker>().setSync(false);

            Bus.setBus(new SimBus(Cramos.get()));

            Log.tsDeltaMode = false;

            this.cramos.getClock().setVirtualClockTo(pRun.context.start.Value.AddDays(-1), "Init", false);

            SimulatedDB.MATERIALIZE_PNLS = pRun.context.save;
         //   MicroMetric.MONTECARLO = true;
            MicroMetric.HISTORIZE = true;
            MicroMetric.SUBSAMPLING = true;

        
            Log.info("SIMULATOR", "Simulator spooling real historical values starting from (" + start + ")");

            if (this.mod<Spooler>().start(pRun.context.start.Value, pRun.context.stop, this.cramos.getTimeline().startLineUp) == false)
                return false;
 
            return true;             
        }

        public override bool runProcessActivated(Run pRun)
        {
            if (base.runProcessActivated(pRun) == false)
                return false;

            this.mod<DBMS>().reset(x => { return new SimulatedDB(this.cramos, true, x); });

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
            if (simulationFinished)
                return;

            Log.info("SIMULATOR", "Simulator on ("+String.Join(',', this.run.workitems)+") progressed (" + this.run.progress.Percent() + ")");

            base.reportProgress();          
        }


        public override Dictionary<ExchangeClient.EXCHANGE, ExchangeClient> getExchanges()
        {
            return exchanges;
        }

        async public override Task<string> getDescription()
        {

            if (this.run == null)
                return "Simulating";

            return "Simulating (" + this.run.context.strategy + ") over (" + this.run.context.workitems.limit(9) + ")";
        }
         
        private void calculateReports()
        {
            var r = Report.reportOn(this.run, false);            

            this.cramos.db.upsert<SynthesisReport>(r);

            Log.debug("SIMULATOR", "Calculated final Report with netpnl (" + r.netpnl.R(4) + ") at coverage (" + this.run.progress.R(4) + ")");
        }

        public override bool receiveUpdate(iUpdate pUpdate)
        {

            if (base.receiveUpdate(pUpdate) == false)
                return false;

            if (this.run.context.save && (pUpdate is OrderUpdate || pUpdate is PNLUpdate))
            {
                foreach (var sec in this.exchanges.Values)
                    (sec as SimExchangeClient).receiveUpdate(pUpdate);
            }
            /*
            if (pUpdate is SimulationCandlesSynch)
            {
                var data = (pUpdate as SimulationCandlesSynch).candles;

                foreach (var asset in this.assets.getSelected(Asset.FLAGS.TRADING))
                {
                    var candles = data.ToDictionary(x => x.Key, x => x.Value.Where(y => y.asset == asset.id).ToList());
                    //asset.instrumentMng.injectCandles(candles, true);
                    throw new Exception("Candle synching not supported anymore");
                }
            }*/


            if (pUpdate is MaterializedHistoryEnded && this.run != null)
            {

                foreach (var asset in this.assets.getSelected(Asset.FLAGS.TRADING))
                {
                    if (asset.position.getExposure()!=0)
                        this.mod<Broker>().triggerUnrealizedPNL(asset);

                    asset.setFlag(Asset.FLAGS.TRADING, false);
                    //Log.console("Price of asset " + asset.price);

                    if (Settings.SIM_DUMP_ORDERBOOK_ON_FINISH)
                        asset.instrumentMng.ActiveInstrument.orderbook.Print();

                    this.simulationFinished = true;

                }

                var update = pUpdate as MaterializedHistoryEnded;

                if (update.start.HasValue && update.stop.HasValue)
                {
                    var runtime = (double)(Cramos.RealNow() - this.run.started.Value).TotalSeconds;
                    var timeframe = (double)(update.stop.Value - update.start.Value).TotalSeconds;
                    var acceleration = timeframe / runtime;
                    var dps = this.run.getDPS();


                    Log.file("simulations", this.run.id + "> Simulation on (" + this.run.context.strategy + ") ran (" + this.run.datapoints.R() + ") datapoints from ("+(((update.stop-update.start)?.Days) ?? 0)+") days, simulated timeframe started at (" + update.start.Value.R() + ") with stop (" + update.stop.Value.R() + ") with acceleration (" + acceleration.R(0) + "x) with (" + dps.R() + " dp/s) ");
                }

                // this.cramos.disableTimers();

                this.runDatasetFinished(this.run);
            }

            if (pUpdate is SpoolProgressUpdate)
            {                
                this.setRunProgress((pUpdate as SpoolProgressUpdate).progress, 0);

                this.calculateReports();

                Bus.notify(new RunUpdate(RunUpdate.STATE.UPDATE, this.run));
            }


            if (pUpdate is PNLUpdate)
            {/*
                var update = pUpdate as PNLUpdate;

                var asset = this.assets.get(update.id);
                if (asset != null)
                {
                    Log.debug("TRADER", "Updated position for asset (" + asset.fqsymbol + ")");
                    asset.setPosition(this.db.getPosition(asset));
                }*/
            }/*

            if (pUpdate is OrderUpdate)
            {
                var update = pUpdate as OrderUpdate;
                var asset = this.assets.get(update.asset);

                Log.debug("UPDATES", "Received order update for (" + asset.fqsymbol + ")");
            }
            */
            return true;
        }


        public override bool runDatasetFinished(Run pRun)
        {
            if (base.runDatasetFinished(pRun) == false)
                return false;

            this.run.progress = 1;

            this.sMng.close();

            Feed.Instance.log();
            this.cramos.getSimExchange().logState();

            this.cramos.exit(Exit.CODES.OK, "Reached test limit");

            return true;
        }
        /*
        public bool simulate(Run pRun, Asset pAsset, double pPreviousPrice)
        {

            this.exchange.evaluateOrders(pAsset);

            position = this.decider.decide(pAsset, false);

            if (position != null)
            {
                if (this.mod<Accounting>().getRunnerFreeBudget() > position.cost * Settings.FREE_BUDGET_SAFETY_MARGIN_FACTOR)
                {
                    if (this.mod<Broker>().openPosition(pAsset, position) == false)
                        return false;
                }
                else
                    this.mod<Counter>().Count("BudgetLimitation", 1);
            }

            return true;
        }
        */
        public static Plan spawn(Params pParams = null)
        {
            return Plan.spawn<Simulator>(pParams ?? new Params()
            {
                profile = false,
            });
        }
    }
}
