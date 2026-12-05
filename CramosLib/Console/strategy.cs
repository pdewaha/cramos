using Dapper;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NumSharp.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Contrib.Train;

namespace Cramos.Commands
{
    public class strategy : Command
    {
 
        public override void help()
        {
            Log.console("strategy build <experimentid>  <parms label=...>");
            Log.console("strategy copy <id|label> <parms label= ...>");

            Log.console("strategy inspect <id|label>");
            Log.console("strategy deploy <id|label> <env>");            
            Log.console("strategy list");
            Log.console("strategy rename <id|label> <newlabel>");
            Log.console("strategy delete <id|label>");
            Log.console("strategy wipe");
        }


        async public Task<bool> deploy(string pID, string pEnv)
        { 
            var strategy = Strategy.fromDB(pID.Trim());
            if (strategy == null)
                throw new Fail("Strategy (" + pID + ") not found");

            if (pEnv == null)
                throw new Fail("Please specify environment (" + Cramos.ENV.LAB.ToString() + ", " + Cramos.ENV.PROD.ToString() + ")");

            if ((pEnv.match(Cramos.ENV.LAB.ToString()) || pEnv.match(Cramos.ENV.PROD.ToString())) == false)
                throw new Fail("Env (" + pEnv + ") not supported");

            Log.console("Publishing strategy (" + strategy.id + ")");

            await Utils.run(() =>
            {
                if (new Syncher(this.cramos, this.evalEnv(pEnv)).syncStrategies(new List<long>() { strategy.id }) == false)
                    Log.console("Synch failed...");

                Log.console("Done..");
            });

            return true;
        }

        async public Task<bool> inspect(string[] pTokens)
        {
            var c = this.parseStrat(pTokens);
            var e = Report.onStrategy(c.strat.id);

            var m = new Matrix(13);
                       
            c.strat.fillMatix(m);
            m.add("Launches", e.launches);               
            m.printHorizontal();

            if (e.report != null)
            {
                m = new Matrix(14);

                e.report.fillMatrix(m);
                m.printVertical();
            }

            Log.console("\nDone\n");

            return true;
        }
     
         
    

        async public Task<bool> rename(string pID, string pLabel)
        {

            if (pLabel == null || pLabel.Length < 3)
                throw new Fail("Unacceptable label");

            var strategy = Strategy.fromDB(pID.Trim());
            if (strategy == null)
                throw new Fail("Strategy (" + pID + ") not found");

            var label = pLabel.Replace("label=", "", StringComparison.OrdinalIgnoreCase);

            var newLabel = Strategy.fromDB(label);
            if (newLabel != null && newLabel.id != strategy.id)
                throw new Fail("Strategy can't be renamed, label already used (" + label + ")");

            strategy.label = label;
            strategy.parameters.label = label;

            this.db.upsert<Strategy>(strategy);

            Log.console("Done..");
            return true;
        }


        async public Task<bool> build(string[] pTokens)
        {
            var parms = this.getParms(pTokens.Skip(1).ToArray());
            if (parms == null)
                throw new Fail("Parameters failed");

            var id = long.Parse(pTokens[0].Trim());

            parms.label = parms.label ?? id.ToString("X");

            Log.console("Building strategy (" + id + ") with specific parms (" + (pTokens.Count() - 2) + "#)");

            var experiment = this.db.get<Experiment>(id);
            if (experiment == null)
                throw new Fail("Experiment (" + id + ") not found");

            var strategy = Strategy.fromExperiment(parms.label, experiment, parms);

            strategy.id = this.cramos.db.getID();
            if (this.requestConfirm("Please confirm", strategy.parameters) == false)
                return true;

            this.db.upsert<Strategy>(strategy);

            Log.console("Done..");

            return true;
        }


        async public Task<bool> copy(string[] pTokens)
        {
            var c = this.parseStrat(pTokens);

            if (c.parms.label == null)
                throw new Fail("Please provide label for copy");

            c.strat.source = this.cramos.environment+c.strat.id.ToString();
            c.strat.id = this.cramos.db.getID();            
            c.strat.label = c.parms.label;
            c.strat.created = Cramos.RealNow();
            c.strat.updated = Cramos.RealNow();
            c.strat.parameters = c.parms.cloneAndMerge(c.strat.parameters);

            if (this.requestConfirm("Please confirm new copy", c.strat.parameters) == false)
                return true;
             
            this.db.upsert<Strategy>(c.strat);

            Log.console("\nDone\n");

            return true;
        }


        async public Task<bool> modify(string[] pTokens)
        {
            var c = this.parseStrat(pTokens);
        
            if (c.parms.label!=null)
                c.strat.label = c.parms.label;

            c.strat.updated = Cramos.RealNow();
            c.strat.parameters = c.parms.cloneAndMerge(c.strat.parameters);

            if (this.requestConfirm("Please confirm new copy", c.strat.parameters) == false)
                return true;

            this.db.upsert<Strategy>(c.strat);

            Log.console("\nDone\n");

            return true;
        }


        async public Task<bool> wipe()
        {

            if (this.cramos.isProd())
                throw new Fail("Not allowed in production");

            if (this.requestConfirm("Confirm wipe of all stratgies") == false)
                return false;

            this.cramos.db.execute("DELETE from strategy");

            Log.console("Done..");

            return true;
        }


        async public Task<bool> list()
        {
            var strats = this.db.Query<Strategy>("SELECT * FROM strategy ORDER BY id DESC");

            var m = new Matrix(13);

            foreach (var strat in strats)
            {                
                strat.fillMatix(m, false);

                var e = Report.onStrategy(strat.id);
                m.add("Launches", e.launches);
                m.add("PNL", e.report!=null ? e.report.pnl.R(2) : "-");
            }

            m.printVertical(x => Log.console(x));

            if (strats.Count == 0)
                Log.console("Empty list");

            Log.console("\nCount " + strats.Count()+"\n");
            return true;
        }


        async public Task<bool> delete(string pID)
        {
            var strategy = Strategy.fromDB(pID.Trim());

            if (strategy == null)
                throw new Fail("Strategy (" + pID + ") not found, already deleted");

            this.db.execute("DELETE FROM strategy WHERE id = @id", new { id = strategy.id });

            Log.console("Done..");

            return true;
        }

        /*
        async public Task<bool> pnls(string pExperiment = null)
        {

            Log.console("Analyzing experiment");

            if (pExperiment == null)
                throw new Fail("Please provide label or id");

            if (Utils.isNumeric(pExperiment) == false)
                throw new Fail("Unknown experiment: " + pExperiment);

            List<TradingReport> reports;

            var runID = long.Parse(pExperiment);
            var pnls = this.db.loadPNLs(runID);

            if (pnls.Count() == 0)
            {
                Log.console("No PNLs found, maybe not saved\n");
                return true;
            }

            var m = new Matrix(13, true);

            foreach (var pnl in pnls)
                pnl.fillMatrix(m);

            m.printVertical(x => Log.console(x), 500, true);

            return true;
        }*/
    }
}
