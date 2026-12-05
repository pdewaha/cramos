using CommandLine;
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
    public class sim : Command
    {

        public override void help()
        {
            Log.console("sim analyze <experimenid>");
            Log.console("sim pnls <experimentid>");
            Log.console("sim list");
        }
        public override string howto()
        {
            return @"
Process:  Fabric -> Experiments (top X) -> strategy with label&model -> Deployed

Use fabric to train models:

plan fabric model=Satellite start=-250 stop=-240 DOTUSDT-BBF


Use fabric to create experiments:

Parallelize simulations in fabric
plan fabric start=-10 stop=-8 strategy=TestStrategy alpha=70 budget=50000 optimize=false WORKERS=X DOT*


How to cancel killing in fabric:
plan fabric start=-10 stop=-8 strategy=TestStrategy alpha=70 budget=50000 optimize=false DOT*


plan fabric start=-10 stop=-8 strategy=TestStrategy alpha=70 budget=50000 tradesize=10 verbose=true DOT*

plan fabric start=-10 strategy=LatencyMockStrategy  alpha=[1-2/10] budget=400 tradesize=1 verbose=true ICP*
plan fabric start=-10 strategy=TestStrategy  features=true machinelearning=true  alpha=70 budget=50000 tradesize=10 verbose=true ICP*
plan fabric .... logfile=logfile.txt ICP*

Writing Feature Files:
plan fabric .... output=testdataset ICP*

<More commands use strat help or strat howto>

fabric list // Show past experiments

Example command:
plan fabric start=-10 stop=-5 strategy=TestStrategy budget=50000 tradesize=10 takeprofit=10 stoploss=-5 verbose=true DOT*

";
        }

        async public Task<bool> list()
        {
            ExperimentHelper.logListing();

            Log.console("Done..");

            return true;
        } 
        async public Task<bool> report(string pExperiment = null)
        {
            return await this.analyze(pExperiment);
        }

        async public Task<bool> analyze(string pExperiment = null)
        {
            Log.console("Analyzing experiment");

            /*
            this.Assert(Utils.isNumeric(pExperiment) == false, "Not a valid experiment id");

            var experiment = this.db.get<Experiment>(long.Parse(pExperiment));

            this.Assert(experiment == null, "Experiment not found");

            var matrix = new Matrix(12);
            experiment.fillMatrix(matrix, true);
            matrix.printHorizontal();
            */

            List<TradingReport> reports;

            if (pExperiment != null)
                reports = this.db.Query<TradingReport>("SELECT * FROM tradingreport WHERE id=@id", new { id = long.Parse(pExperiment) });
            else
                reports = this.db.Query<TradingReport>("SELECT * FROM tradingreport ORDER BY id desc limit @limit", new { limit = 20 });

            if (reports != null || reports.Count > 0)
                Report.Performance(reports.ToArray(), null);
            else
                Log.console("No data found");

            return true;
        }

        async public Task<bool> models(string pExperiment = null)
        {

            var packs = Cramos.get().db.Query<ModelPackage>("SELECT * FROM modelpackage order by updated desc");

            var m = new Matrix(14, true);

            foreach (var e in packs)
            {
                e.fillMatrix(m);             
            }

            if (packs.Count() == 0)
                Log.console("Empty list");

            m.printVertical(x => Log.console(x, true));

            return true;
        }
         

        async public Task<bool> wipe()
        {

            if (this.requestConfirm("Confirm wipe of all experiments") == false)
                return false;

            ExperimentHelper.wipe();

            Log.console("Done..");

            return true;
        }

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
        }
    }
}
