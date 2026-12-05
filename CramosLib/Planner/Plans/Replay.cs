using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{/*
    class Replay : Simulator
    {
        public static string TAG = typeof(Replay).Name;

   
        async public override Task<bool> executeRun(Run pRun)
        {
          
            if (await base.executeRun(pRun) == false)
                throw new Fail("Base fail");
          

            if (await this.mod<Spooler>().start(start, stop, Spooler.TIMELINE.PAST, Spooler.SOURCE.DISK, this.assets, false) == false)
                new Fail("Spooler start fail");

            return true;
        }

        async public override Task<string> getDescription()
        {
            return "Replay simulation with budget (" + (this.data.context.budget) + ") over frame ( -" + this.data.context.start.Value + " days) to  (" + this.data.context.stop ?? "null" + ")";
        }



        public override bool receiveUpdate(iUpdate pUpdate)
        {


            if (base.receiveUpdate(pUpdate) == false)
                return false;


            if (pUpdate is TradeUpdate)
            {
                bool success = false;
                Asset asset = null;
                double priceChange = 0;

                if (pUpdate.id== (3356689275))
                {
                    var halt = true;
                }

                    //#if !RELEASE
                    using (crono.start("SimulatorPrepare"))
                {
//#endif
                    var update = pUpdate as TradeUpdate;
                    asset = this.assets.get(update.asset);

                    this.setRunProgress(pUpdate.datetime, 1);
                    this.cramos.setVirtualClockTo(update.datetime);

                    priceChange = Math.Abs(1d -(update.price / asset.price));

                    success = asset.update(pUpdate);
//#if !RELEASE
                }
//#endif

                if (success)
                {
//#if !RELEASE
                    using (crono.start("SimulationComputation"))
                    {
//#endif
                        this.mod<Computer>().compute(asset, null, true,  Settings.COMPUTER_VERSION, false);
//#if !RELEASE
                    }

                    using (crono.start("StrategyEvaExe"))
                    {
//#endif
                        if (priceChange > this.run.context.pricechange && asset.hasPosition() == false)
                        {
                            Position position = null;

                            position = this.mod<Decider>().decide(asset, this.data.context);

                            if (position != null)
                            {

                                if (this.mod<Accounting>().getRunnerFreeBudget() > position.cost * Settings.FREE_BUDGET_SAFETY_MARGIN_FACTOR)
                                {
                                    if (this.mod<Broker>().openPosition(asset, position) == false)
                                        return false;
                                }
                                else
                                    this.mod<Counter>().Count("BudgetLimitation", 1);

                            }
                        }

                        (this.cramos.getExchanges().First().Value as SimulatedExchange).evaluateOrders(asset);
                    }



                    //     this.mod<Broker>().receiveUpdate(pUpdate);
//#if !RELEASE
                }
//#endif

        }

            if (pUpdate is MaterializedHistoryEnded && this.run != null)
            {
                this.runDatasetFinished(this.run);
            }

            return true;
        }


        public static Plan spawn(Params pParams = null)
        {
            return Plan.spawn<Replay>(pParams ?? new Params()
            {
                check = true
            });
        }
    }*/
}
