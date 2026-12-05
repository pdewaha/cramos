using Cramos.Framework.Pipeline;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SharpLearning.Neural.Optimizers;
using SharpLearning.Optimization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;
using Tensorflow.Contrib.Train;
using static Cramos.Scan;

namespace Cramos
{
    public class Scan : MasterPlan<ScanPad>
    {
        public static string TAG = typeof(Scan).Name;

        private ScanOptimizer optimizer;

        public class ScanPad : MasterPlan<ScanPad>.Pad
        {
            public double[] optimizerParms;
            public Dictionary<string, double> variables;
            public TaskCompletionSource<Probe> tcs;
        }

        private string target => this.data?.context?.model;

//        private Stack<Params> space;

        public override Run spawnRun()
        {

            var run = base.spawnRun();
            if (run == null)
                throw new Fail("Base Spawn fail");


            if (this.isContextValid()==false)
                throw new Fail("No valid simulation strategy or model");

            var isPinned = Utils.isSubClass<PinnedMLModel>(this.target);

            if (isPinned || (this.data?.context.unique ?? false))
            {
                var asset = this.popAsset();
                if (asset == null)
                    throw new Fail("No assets found");

                return Run.spawn(this, new string[] { asset.fqsymbol }, new Params()
                {
                });
            } else
            {
                var assets = this.popAssets();
                if (assets == null || assets.Count==0)
                    throw new Fail("No assets found");

                return Run.spawn(this, assets.ToSymbols(), new Params()
                {
                });
            }
        }

        protected override long spaceSize => this.optimizer!=null ? this.optimizer.totalExpectedCalls : iterations* (long)this.run.context.workers;

        protected int iterations => (int)this.run.context.iterations;

        protected override Plan createPlan(ScanPad pPad) => Fabric.spawn(pPad.parms);

        protected override COMMAND analyze(ScanPad pPad) => COMMAND.CONTINUE;

        protected override void finalize(ScanPad pPad)
        {
            Log.debug("SCAN", "Scan with run ("+pPad.id+") and vars ("+pPad.parms.describeVars()+") finished");

            if (pPad.runid.HasValue)
            {
                var probe = Cramos.get().db.get<Probe>(pPad.runid.Value);
                
                if (pPad.tcs != null)
                {
                    pPad.tcs.SetResult(probe);
                }
            }

        }

        private bool isContextValid() => this.target != null && Utils.classExists<Model>(this.target);
      
        async public override Task<bool> executeRun(Run pRun)
        {
            try
            {

                if (await base.executeRun(pRun) == false)
                throw new Fail("Base run failed");

                if (this.isContextValid()==false)
                    throw new Fail("No model to execute");

                this.assets = await getAssetsFrom(pRun);

                this.exitOnFinished = true;
             //   var unfolder = new Unfolder(pRun.context, this.getDimensions(pRun.context));
                //this.space = new Stack<Params>(unfolder.unfold());
                
                this.optimizer = new ScanOptimizer(pRun.context);

             


                if (this.optimizer.isNonce)
                {
                    Log.info("OPTIMIZER", "%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%");
                    Log.file("scans", "Scan run [" + this.run.id + "]  in single execution mode");
                    Log.info("OPTIMIZER", "%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%");
                    this.startRun(this.optimizer.getStaticVariables(), new double[0]);
                }
                else
                {

                    Log.info("OPTIMIZER", "%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%");
                    Log.file("scans", "Scan run [" + this.run.id + "]  using (" + this.iterations + ") iterations");
                    Log.info("OPTIMIZER", "%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%");
                    if (this.optimizer.run(this.startRun,  Math.Max(1,(int) pRun.context.workers), this.iterations, pRun.context.optimize) == false)
                        return false;
                }
            }
            finally
            {
                await this.waitUntilDone();
            }

            return true;
        }
         
       
        private OptimizerResult startRun(Dictionary<string, double> pParms, double[] pRawParms)
        {

            var vars = string.Join(",", pParms.Select(x => x.Key + ":" + x.Value.R(5)));

            Log.info("Scan", "Scan asked to launch: [" + vars+"]");

            var runParms = this.run.context.cloneAndMerge();

            foreach (var item in pParms)
            {
                runParms.set(item.Key, item.Value);
                runParms.Variables.setInstance(item.Key, (decimal) item.Value);
            }

            /*
            Thread.Sleep(1000);

            Log.console("Wrapping one up");

            return new OptimizerResult(pRawParms, 1);

            */
           
            var pad = base.start(runParms);

            if (pad == null)
            {
                Log.error("SCAN", "Couldn't start a subprocess");
                return null;
            }

            pad.optimizerParms = pRawParms;
            pad.variables = pParms;
            pad.tcs = new TaskCompletionSource<Probe>();

            
            Log.info("SCAN", "Worker blocking by TCS");

            var probe = pad.tcs.Task.GetAwaiter().GetResult();

            Log.info("SCAN", "Worker feed from TCS");

            var isSimEnabled = pad.parms.simonly || (pad.parms.validateonly == false && pad.parms.learnonly == false);

            var kpi = 0d;
            double error = 0;

            if (probe == null)
                return new OptimizerResult(pRawParms, double.NaN);

            if (isSimEnabled)
            { 
                kpi = probe.calculateSimulationKPI();
                error = double.IsRealNumber(kpi) ? -1*kpi: double.PositiveInfinity;        
            }
            else
            {
                kpi = probe.calculateMLKPI();
                error = double.IsRealNumber(kpi) ?  1-kpi : double.PositiveInfinity;
            }            
            Log.info("SCAN", "Scan optmiziation probe finished with netpnl ("+probe.netpnl+") caccuracy ("+probe.caccuracy+") and kpi (" + kpi + "), used variables ["+vars+"]");
            

            return new OptimizerResult(pRawParms, error);
            //*/
        }


        public string[] getDimensions(Params pP)
        {
            var result = new List<string>();

            var model = Utils.getInstance<IFeatureModel>(pP.model);
            if (model != null)
                result.AddRange(model.getDimensions(Fabric.STAGE.FEATUREBUILDER));

            return result.ToArray();
        }
        async public override Task<string> getDescription()
        {
            if (this.run == null)
                return "Scan without a run, yet";

            return "Scan for ("+this.target+"), space size (~"+this.spaceSize+") with progress ("+this.run.progress.Percent()+")";
        }

        public override bool receiveUpdate(iUpdate pUpdate)
        {
            if (base.receiveUpdate(pUpdate) == false)
                return false;              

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
    
        public static Plan spawn(Params pParams = null)
        {
            return Plan.spawn<Scan>(pParams.cloneAndMerge(new Params()
            {
            }));
        }

      
    }
}
