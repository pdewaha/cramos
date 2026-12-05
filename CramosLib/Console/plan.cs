using Cramos.Framework.Planner.Plans.Leecher;
using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class plan : Command
    {

        public override void help()
        {
            Log.console("plan import [PATTERN]");
            Log.console("plan import rebuild=true [PATTERN]");
            Log.console("plan import start=-250 stop=-20 recheck=true [PATTERN]");
            
            

            //Log.console("plan check start=-250 stop=-20 social=true [SYMBOL]");
            //            Log.console("plan compile [refresh=true|false] [symbol] // without refresh, it compiles heuristically");
            //Log.console("plan errors");
            Log.console("plan kill [PLANID]");
            Log.console("plan list");
            Log.console("plan trader <strategy> [strategy=<class|label|id> SYMBOL]");
            Log.console("plan simulator budget=[] strategy=<class|label|id> start=[] stop=[]  [SYMBOL]");
            Log.console("plan fabric budget=[] strategy=<class|label|id> start=[] stop=[] [SYMBOL]");

            Log.console("plan deploy env=<string> [SYMBOLS]");
            Log.console("plan slogs [SYMBOLS]");
            Log.console("plan leecher <..> // download exu & csv");
        }

        public override string howto()
        {
            return @"

##  SIMULATOR

// History of ICP using start
plan simulator start=-10 strategy=TestStrategy budget=500 tradesize=10 verbose=true ICP*

// Made up datapoints (dp=price)
plan simulator datapoints[1,2,3] strategy=TestStrategy budget=500 tradesize=10 verbose=true ICP*

// Using Mock data sets from MockStrategy
plan simulator strategy=TestMockStrategy budget=500 tradesize=10 verbose=true ICP*

// For pnl analysis
plan simulator savepnls=true strategy=TestMockStrategy budget=500 tradesize=10 verbose=true ICP*

// Only runs checks ca
plan import recheck=true verbose=true start=-XXX *

plan import rebuild start=-XXX ICP*

plan import FTMUSD*

plan import fundamentals // import all fundamental flagged items";
             
        }

        async public Task<bool> inspect(string pPID = null)
        {
            this.Assert(Utils.isNumeric(pPID) == false, "Please specify plan id");

            var plan = Plan.load(long.Parse(pPID));
            if (plan == null)
                Log.warning("PLAN", "Couldn't find plan (" + plan.getID() + ")");

            Log.console("Errors for plan (" + plan.getID() + ")");

            foreach (var error in plan.data.result.errors)
                Log.console(error, true, false);

            Log.console("Found " + plan.data.result.errors.Count(), true, false);

            Log.console("Messages for plan (" + plan.getID() + ")");

            foreach (var msg in plan.data.result.messages)
                Log.console(msg, true, false);
            
            return true;
        }

        async public Task<bool> list(string pPID = null)
        {

            var plans = this.db.Query<PlanData>("SELECT * FROM plan ORDER BY updated DESC LIMIT 30");

            this.Assert(plans == null || plans.Count == 0, "No plans found");

            var m = new Matrix(16);

            foreach (var plan in plans)            
            {
                m.add("ID", plan.id, 10);
                m.add("TYPE", plan.tag);
                m.add("STATE", ((Plan.STATE) plan.state).ToString());
                m.add("LABEL", plan.label ?? "");
                m.add("Master", plan.master ?? -1);
                m.add("CREATED", plan.created.R());
                m.add("FINISHED", plan.finished.HasValue ? plan.finished.R() : "");
                m.add("#Workitems", plan.workitems.Count(), 14);
                m.add("#DP", (int)plan.datapoints);

                var msg = (plan.result.messages.Count() > 0 ? plan.result.messages.First() : plan.result.errors.FirstOrDefault()) ?? "";

                msg = msg.Split('\n').First();

                m.add("MSG", msg);               
            }

            m.printVertical();

            return true;
        }

        
        async public Task<bool> kill(string pPID)
        {
            var pid = long.Parse(pPID);

            var plan = this.db.getFirst<PlanData>("SELECT * FROM plan WHERE id=@id", new { id = pid });

            this.Assert(plan == null, "Plan not found");
            this.Assert(plan.finished != null, "Plan already finished");

            
            if (this.requestConfirm("Kill plan (" + pid + ")") == false)
                return true;

            Log.console("Sending kill commands (" + pid + ")");

            Bus.notify(new PlanKillRequest(Cramos.RealNow(), pid));

            return true;
        }


        async public Task<bool> benchmark(string[] pTokens)
        {
            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return true;
            }

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");            

            if (this.requestConfirm("Continue submission", parms) == false)
                return true;

            return Benchmark.spawn(parms).start();
        }

        async private Task<Plan> launchGenericPlan(string[] pTokens, GenericPlan.SERVICES pService)
        {
            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return null;
            }

            //parms.service = (long)pService;
            parms.workitems = this.cramos.getAssets().getUsingPolicy(parms.workitems).getSelected(Asset.FLAGS.WHITELISTED).ToSymbols();

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");

            if (this.requestConfirm("Continue submission", parms) == false)
                return null;

            return GenericPlan.spawn(parms, pService);
        }


        async public Task<bool> deploy(string[] pTokens)
        {
            var plan = await this.launchGenericPlan(pTokens, GenericPlan.SERVICES.DEPLOY);
            if (plan == null)
                return false;

            return plan.start();
        }


        async public Task<bool> recheck(string[] pTokens)
        {
            var commands = new List<string>(pTokens);
            commands.Insert(0, "recheck=true");

            return await import(commands.ToArray());
        }
        async public Task<bool> rebuild(string[] pTokens)
        {
            var commands = new List<string>(pTokens);
            commands.Insert(0, "rebuild=true");

            return await import(commands.ToArray());
        }

        async public Task<bool> import(string[] pTokens)
        {

            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return true;
            }

            parms.workitems = this.cramos.getAssets().getUsingPolicy(parms.workitems).getSelected(Asset.FLAGS.WHITELISTED).ToSymbols();

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");

            if (this.requestConfirm("Continue submission", parms) == false)
                return true;

            return Import.spawn(parms).start();
        }

        async public Task<bool> writer(string[] pTokens)
        {

            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return true;
            }

            parms.workitems = this.cramos.getAssets().getUsingPolicy(parms.workitems).getSelected().ToSymbols();

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");
            
            if (this.requestConfirm("Continue submission", parms) == false)
                return true;

            return Writer.spawn(parms).start();

        }


        async public Task<bool> leecher(string[] pTokens)
        {
            var parms = this.getParms(pTokens, pTokens.Length >= 1);

            if (parms.workitems == null || parms.workitems.Length == 0)
            {
                parms.workitems = new string[] { "all" };
            }

            if (this.requestConfirm("Start leecher", parms) == false)
                return true;

            return Leecher.spawn(parms).start();
        }

        /*
        async public Task<bool> slogs(string[] pTokens)
        {
            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return true;
            }

            parms.workitems = this.cramos.getAssets().getUsingPolicy(parms.workitems).getSelected().ToSymbols();

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");

            if (this.requestConfirm("Continue submission", parms) == false)
                return true;

            return Leecher.spawn(parms).start();
        */

        /*  async public Task<bool> replay(string[] pTokens)
          {

              var parms = this.getParms(pTokens);
              if (parms == null)
              {
                  Log.console("Aborted..");
                  return true;
              }

              this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");
              this.Assert(parms.strategy== null || Strategy.spawn(parms, null) == null, "Unknown strategy");
              this.Assert(parms.start.HasValue == false, "Unknown start day");
              this.Assert(parms.budget == 0, "No budget specified");

              if (this.requestConfirm("Continue submission") == false)
                  return true;

              return Replay.spawn(parms).start();

          }
        */
        /*
        async public Task<bool> simulator(string[] pTokens)
        {
            var parms = this.evaluteExecutionParms(pTokens);

            this.Assert(parms == null, "No execution context found");

            if (this.requestConfirm("Continue submission", parms) == false)
                return true;

            return Simulator.spawn(parms).start();
        }*/

        private Params evaluteExecutionParms(string[] pTokens)
        {
            var parms = this.getParms(pTokens, pTokens.Length > 1);
            if (parms == null)
            {
                Log.console("Aborted..");
                return null;
            }

            if (parms.strategy == null && pTokens.Length > 0 && Strategy.classOrStrategyExists(pTokens[0]))
                parms.strategy = pTokens[0];

            this.Assert(parms.strategy == null || Strategy.classOrStrategyExists(parms.strategy) == false, "Unknown strategy");

            if (Utils.classExists<UniqueAssetStrategy>(parms.strategy))
                parms.workitems = this.cramos.getAssets().getUsingPolicy(parms.workitems).getSelected().ToSymbols();
            else
                parms = parms.cloneAndMerge(Strategy.fromDB(parms.strategy).parameters);

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");
            this.Assert(parms.budget == 0, "No budget specified");

            return parms;
        }
        async public Task<bool> trader(string[] pTokens)
        {
           
            var parms = this.evaluteExecutionParms(pTokens);
            this.Assert(parms == null, "No execution context found");

            if (parms.subaccount == null)
                Log.warning("PLAN", "Warning, no subaccount is defined, default will be used");

            if (this.requestConfirm("Continue submission", parms) == false)
                return true;

            return Trader.spawn(parms).start();
        }


        async public Task<bool> scan(string[] pTokens)
        {

            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return true;
            }

            parms.workitems = this.cramos.getAssets().getUsingPolicy(parms.workitems).getSelected().ToSymbols();
     
            var haveModel = parms.model == null || Utils.classExists<Model>(parms.model);
            var isPinned = Utils.isSubClass<PinnedMLModel>(parms.model);

            parms.unique = haveModel && isPinned;
         
            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");
            this.Assert(haveModel==false, "Unknown strategy or model");
            this.Assert(parms.start.HasValue == false, "Unknown start day");

            if (this.requestConfirm("Continue submission", parms) == false)
                return true;

            return Scan.spawn(parms).start();

        }

        async public Task<bool> sim(string[] pTokens)
        {

            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return true;
            }

            parms.workitems = this.cramos.getAssets().getUsingPolicy(parms.workitems).getSelected().ToSymbols();

            var haveStrategy = parms.strategy != null && Strategy.classOrStrategyExists(parms.strategy);

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");
            this.Assert(parms.start.HasValue == false, "Unknown start day");
            this.Assert(haveStrategy && parms.budget == 0, "No budget specified");

            if (this.requestConfirm("Continue submission", parms) == false)
                return true;

            return Sim.spawn(parms).start();

        }
    }
}
