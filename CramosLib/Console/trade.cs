using Bybit.Net.Objects.Models.Spot.v3;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class trade : Command
    {
         
        private Accounting accounting => this.cramos.mod<Accounting>();

    

        public override void help()
        {
            Log.console("trade list"); // show latest traders and active first?
            Log.console("trade accounts");
            Log.console("trade report <RunID or null>");
            Log.console("trade start <id|label> <parms>");
            Log.console("trade stop <id|label>"); ;
        }



        async public Task<bool> start(string[] pTokens)
        {
            var c = this.parseStrat(pTokens);

            var parms = c.parms.cloneAndMerge(c.strat.parameters);

            parms.id = c.strat.id;

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets specified");
            this.Assert(parms.strategy == null || parms.strategy.Length == 0, "No strategy specified");

            if (this.requestConfirm("Confirm launch of (" + c.strat.label + ")", parms) == false)
                return true;

            return Trader.spawn(parms).start();
        }

        private (PlanData plan, Run run) getByFuzzy(string pIDOrLabel)
        {
            var plans = Plan.getPlanByFuzzyID(pIDOrLabel, typeof(Trader));

            this.Assert(plans == null || plans.Count() == 0, "Couldn't find plan");

            var plan = plans.Where(x => x.state == (int)Plan.STATE.WORKING).FirstOrDefault();

            this.Assert(plan == null, "Couldn't find working trader");

            var run = this.db.getFirst<Run>("SELECT * from run WHERE planid=@planid", new { planid = plan.id });

            return (plan, run);
        }

        async public Task<bool> stop(string pIDOrLabel)
        {

            if (this.requestConfirm("Confirm stop") == false)
                return true;

            Log.console("Stopping (" + pIDOrLabel+")");

            var result = this.getByFuzzy(pIDOrLabel);
            

            if (result.run!=null)
                this.mod<Cluster>().request(NodeUpdate.TYPE.KILL, result.run.id);

            return true;
        }
        /*
         * 
         *     var plans = this.db.Query<PlanData>("SELECT * FROM plan ORDER BY updated DESC LIMIT 30");

            this.Assert(plans == null || plans.Count() == 0, "No plans found");

            var m = new Matrix(16);

            foreach (var plan in plans)            
            {
                m.add("ID", plan.id, 10);
                m.add("TYPE", plan.tag);
                m.add("STATE", ((Plan.STATE) plan.state).ToString());
                m.add("LABEL", plan.label ?? "");
                m.add("CREATED", plan.created.R());
                m.add("FINISHED", plan.finished.HasValue ? plan.finished.R() : "");
                m.add("#Workitems", plan.workitems.Count(), 10);
                m.add("#DP", (int)plan.datapoints);

                var msg = (plan.result.messages.Count() > 0 ? plan.result.messages.First() : plan.result.errors.FirstOrDefault()) ?? "";

                msg = msg.Split('\n').First();

                m.add("MSG", msg);               
            }

            m.printVertical();
        */

        async public Task<bool> list(string pLimit="25")
        {
            this.Assert(Utils.isNumeric(pLimit) == false, "Please prove maximum list size");

            var traders = this.db.Query<PlanData>("SELECT * FROM plan WHERE tag=@tag ORDER BY updated DESC LIMIT @limit", new { tag = typeof(Trader).Name, limit = long.Parse(pLimit) });
//            var traders = this.db.Query<Run>("SELECT * FROM run where runtype = @type ORDER BY created DESC LIMIT @limit", new { type = typeof(Trader).Name, limit = long.Parse(pLimit) });

            if (traders.Count() == 0)
            {
                Log.console("Empty\n");
                return true;
            }

            Log.console("Top " + pLimit + " traders");

            var m = new Matrix(15);
            
            foreach (var trader in traders)
            {
                var strategy = this.db.get<Strategy>(trader.context.id.Value);
                var state = (Plan.STATE)trader.state;

                var runner = this.db.getFirst<Run>("SELECT * FROM run WHERE planid=@id", new { id=trader.id });
                
                var sReport = runner!=null ? Report.getCachedSynthesisReport(runner.id) : null;

                m.add("PlanID", trader.id, 10);
                m.add("RID", runner != null ? runner.id.ToString() : "", 10);                                
                m.add("State", state.ToString(), -1);
                m.add("Label", trader.label ?? "<nolabel>");
                m.add("Master", trader.master ?? -1);
                m.add("#Asset", trader.workitems.Count(), 8);
                m.add("Assets", trader.workitems.limit(3));                
                
                m.add("Runtime", Utils.TimeSpanToLiteral(Cramos.RealNow()-trader.created), 12);
                m.add("Strategy", strategy!=null ? strategy.label : "<UNKNOWN>", -1);
                m.add("Class", trader.context.strategy, -1);
                m.add("Longs", sReport != null ? sReport.longs : 0, 8);
                m.add("Shorts", sReport != null ? sReport.shorts : 0, 8);
                m.add("PNL", sReport!=null ? sReport.pnl.R(2) : "0", 10);
            }

            m.printVertical(x => Log.console(x, true));
             

            return true;
        }



        async public Task<bool> accounts()
        {

            var accounting = this.cramos.mod<Accounting>();

            var m = new Matrix(14, false);

            int count = 0;

            Log.console("\n####################");

            foreach (var account in this.mod<Accounting>().getAccounts())
            {
                m.add("XCHG", account.exchange, 20);
                m.add("Account", account.subaccount, -1);
                m.add("Quote", account.quote, 20);
                m.add("Budget", account.budget.R(5));
                m.add("Free", account.free.R(5));
                m.add("Leverage", account.leverage.R(5));
                m.add("Max Leverage", account.maxleverage.R(5));
            }

            m.printVertical(x => Konsole.info(x));

            m.Clear(25);

            m.add("Cash on Exchange", accounting.getTotalCashOnExchanges().R(6));
            m.add("Runner Budget", accounting.getRunnerBudget().R(6));
            m.add("Runner Free Budget", accounting.getRunnerFreeBudget().R(6));
            m.add("Savings", accounting.getSavings().R(6));

            m.printVertical(x => Konsole.info(x));

            return true;
        }

        async public Task<bool> inspect(string pIDOrFuzzy)
        {

            var result = this.getByFuzzy(pIDOrFuzzy);

            this.Assert(result.run == null, "Run not found to report on");

            Report.reportOn(result.run, true);

            /*
            var opens = this.cramos.getAssets().getSelected(Asset.FLAGS.TRADING);

            if (opens.Count() > 0)
            {
                Log.console("\nOpen Positions");

                var m = new Matrix(14, false);

                foreach (var asset in opens)
                {
                    if (asset.position != null && asset.position.size != 0)
                    {
                        asset.position.fillMatrix(m, (decimal)asset.price);
                    }
                }

                m.printVertical(x => Konsole.info(x));

            } else
            {
                Log.console("\nNo open positions\n", false);
            }
            Log.console("\n");
            */
            return true;
        }


        /*

           async public Task<bool> sell(string pID)
           {
               long id = 0;
               if (pID == null || pID.Length==0 || long.TryParse(pID.Trim(), out id)==false)            
                   throw new Fail("Invalid id");

               var position = this.db.get<Position>(id);

               if (position == null)
                   throw new Fail("Position not found");

               position.runid = this.cramos.getRunID();
               this.db.upsert<Position>(position);

               var asset = this.cramos.getAsset(position.asset);

               Log.console("Selling position on (" + asset.fqsymbol + ")");

               this.mod<Broker>().sellPosition(position);

               return true;
           }

           async public Task<bool> clear()
           {
               if (this.requestConfirm("ATTENTION, clear all positions?") == false)
                   return true;

               var positions = this.db.Query<Position>("SELECT * FROM position where state = @state", new { state = Position.STATE.OPEN });

               if (positions != null)
               {
                   foreach (var position in positions)
                   {
                       position.runid = this.cramos.getRunID();
                       this.db.upsert<Position>(position);
                       Log.info("TRADE", "Closing position (" + Utils.Unpack(position.asset) + ")");
                       this.mod<Broker>().sellPosition(position);
                   }
               }

               Log.info("TRADE", "Waiting for orders to execute");

               await Task.Delay(2500);

               Log.info("TRADE", "Clearing all orders");

               this.mod<Broker>().closeAllOrders();

               return true;
           }*/
    }
}
