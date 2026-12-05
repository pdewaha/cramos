using CommandLine;
using Cramos.Framework.Pipeline;
using Dapper;
using Microsoft.FSharp.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NumSharp.Utilities;
using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;
using Tensorflow.Contrib.Train;

namespace Cramos.Commands
{
    public class scan : Command
    {

        public override void help()
        {
            Log.console("scan model <model>");
            Log.console("scan describe <model>");
            Log.console("scan tasks");
            Log.console("scan follow");
            Log.console("scan unfollow");
        }

        public override string howto()
        {
            return @"
Process:  Scan -> Models -> TopModel -> Strategy -> Deploy

Use fabric to train models:
    
            plan scan model=Satellite start=-250 stop=-240 [workers=X] [var1=1] [...] [output=...] DOTUSDT-BBF
 
";
        }
        async public Task<bool> follow()
        {

            this.cramos.mod<Cron>().add(Cron.INTERVAL.FifteenSeconds, () => tasks(), "scanFollower");

            return await tasks();
        }

        async public Task<bool> tasks(string pSkip="0")
        {

            var nodes = this.mod<Cluster>().getNodeDetails().GetAwaiter().GetResult();

            var result = this.cramos.db.Query<Run>("SELECT * FROM run where runtype='Scan' order by planid desc offset "+pSkip+" LIMIT 1");// id in ("+String.Join(',', nodes.Select(x=>x.runid).ToList())+")");


            foreach (var item in result)
            {

                var runs = this.cramos.db.Query<Probe>("SELECT * FROM probe where scanid = '" + item.planid + "' order by kpi"); // order by accuracy

                var m = new Matrix(20);
                Probe last = null;

                foreach (var r in runs.TakeLast(20))
                {
                    r.fillMatrix(m, true);

                    last = r;
                }

                m.printVertical(x => Log.console(x));

                var avgRuntime = Utils.TimeToPretty(new TimeSpan(0, 0, 0, (int)runs.Select(x => x.runtime).Average()));
                var avgDatapoints = (int)runs.Select(x => x.datapoints).Average();
                var avgTestsize = (int)runs.Select(x => x.testsize).Average();

                Log.console("#################################################################");

                Log.console("Average runtime: " + avgRuntime + " Average Datapoints " + avgDatapoints + " Average Testsize " + avgTestsize);

                var res = this.cramos.db.Query("SELECT * from scans WHERE id = '" + item.planid + "'").FirstOrDefault();
                if (res == null)
                    throw new Exception("Couldn't find details for plan");

                var avgTime = res.avgruntime;
                var runProgresses = res.avgprogress;
                var waitTime = res.eta;

                var hyperparms = new Dictionary<string, List<(double Value, double Success)>>();

                int i = 0;
                foreach (var probe in runs)
                {
                    var parms = probe.parseHyperParms();

                    foreach (var parm in parms)
                    {

                        if (hyperparms.ContainsKey(parm.Key) == false)
                            hyperparms.Add(parm.Key, new List<(double Value, double Success)>());

                        hyperparms[parm.Key].Add((parm.Value, probe.kpi));
                    }
                }

                Log.console(runs.Count() + " probes\n");

                foreach (var parm in hyperparms)
                {
                    AsciiHeatmap.GenerateHeatmap(parm.Value, parm.Key);
                }

                Log.console("");
                Log.console("Overall progress on scan (" + Utils.Percent((double)(item.progress * runProgresses), 1) + ")");

                Log.console("ETA: " + (waitTime < 0 ? "N/A" : Utils.TimeToPretty(new TimeSpan(0, 0, 0, (int)waitTime))));

            }

            Log.console(result.Count() + " scans");
            Log.console("Done..");

            return true;
        }

        async public Task<bool> unfollow()
        {
            Log.console("Done..");
            this.cramos.mod<Cron>().remove("scanFollower");

            return true;
        }

        async public Task<bool> describe(string pElement)
        {
            var result = Model.describe(pElement);

            Log.console("Name: " + pElement);
            Log.console("Exists: " + result.exists);
            Log.console("Strategy: " + result.isStrategy);
            Log.console("Pinned: " + result.isPinned);

            Log.console("");
            Log.console("Following variables are available");

            var model = Utils.getInstance<Model>(pElement);

            model.dumpContext(false, true);

            Log.console("-----------------------");

            if (result.isStrategy == false)
            {


                if (model is IFeatureModel)
                {
                    var engine = (model as IFeatureModel).getLabelEngine();
                    Log.console("Label engine detected: " + engine.GetType().Name);
                    Log.console("Following vars available on Label Engine");
                    (engine as Context).dumpContext(false, true);
                    Log.console("-----------------------");

                }
            }

            return true;
        }


        async public Task<bool> inspect(string pID = null) => await this.i(pID);

        async public Task<bool> i(string pID= null)
        {


            var probe = Cramos.get().db.get<Probe>(long.Parse(pID));

            if (probe== null)
                throw new Fail("Couldn't find probe");


            var m = new Matrix(14, true);
            probe.fillMatrix(m,false);

            m.printVertical(x => Log.console(x, true));

           Log.console("");

            Log.console("##### Hyperparms ###################################################");
            Log.console("");
            m = new Matrix(18, false);
            foreach (var item in probe.parseHyperParms())
                m.add(item.Key, item.Value.R(6));

            m.printVertical(x => Log.console(x, true));

            Log.console("");

            Log.console("##### Feature Importance ###################################################");
            Log.console("");

            if (probe.features != null)
            {


                var features = probe.parseFeatureImportance();

                if (features.Count() > 0)
                {
                    var kLen = features.Keys.Max(x => x.Length + 5);
                    m = new Matrix(kLen, false);
                    foreach (var item in features)
                        m.add(item.Key, item.Value.R(6));


                    m.printHorizontal(x => Log.console(x, true));
                }
            }
            else
                Log.console("Null");


            Log.console("");
            Log.console("##### Other ###################################################");
            Log.console("");
            m = new Matrix(20, false);
            probe.fillOtherMatrix(m);
            m.printVertical(x => Log.console(x, true));

            Log.console("##### ML Result ####################################################");
            Log.console("");
            Log.console(probe.certaintymatrix);
            Log.console("");


            Log.console("##### ML Result ####################################################");
            Log.console("");
            Log.console(probe.ccfmatrix);
            Log.console("");

            Log.console("##### Conclusion ###################################################");
            Log.console("");
            Log.console("> " + probe.details);
            Log.console("");

            return true;
        }

        async public Task<bool> model(string pModel = null)
        {

            if (pModel == null || Utils.isNumeric(pModel) == false)
                throw new Fail("Please provide id");

            var pack = Cramos.get().db.get<ModelPackage>(long.Parse(pModel));

            if (pack == null)
                throw new Fail("Couldn't find model");

            var m = new Matrix(14, true);
            pack.fillMatrix(m);
            m.printVertical(x => Log.console(x, true));

            m = new Matrix(14, false);

            m.printHorizontal();

            return true;
        }
    }
}
