using Bybit.Net.Objects.Models.Socket.Derivatives.Contract;
using CommandLine;
using Cramos.Framework.Pipeline;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Contrib.Train;
using Tensorflow.Keras.Engine;
using static Cramos.Commands.test;
using static Google.Protobuf.Compiler.CodeGeneratorResponse.Types;

namespace Cramos
{
    public class Fabric : SlavePlan
    {

        private const double UPDATE_NOTIFICATION_INTERVAL = 1;

        public enum STAGE
        {
            FEATUREBUILDER, LABELING, ML, SIMULATION, FINISHED
        };


        public static string TAG = typeof(Fabric).Name;      

        private ModelFeeder featuresBuilder;
        private Labeling labeling;
        private ML ml;
        private FabricSim sim;

        private long iterations;
        private Speed speed;
        private List<Pad> workset;
        private DateTimeOffset? lastNotification;
        private int expectedStages;
        private Fabric.Pad current;
        private Run run;
        private STAGE stage;
        protected DateTimeOffset runStart;

        public class Pad
        {
            public long id => probe.id;
            public FeatureDataSet dataset;
            public IFeatureDataSet trainset;
            public IFeatureDataSet testset;
            public IFeatureModel model;
            public Type trainer;
            public Params parms;
            public string signature;
            public Probe probe;
            public Histogram labelAnalysis;
            public Histogram distanceAnalysis;
            public Histogram predictionsAnalysis;

            public ConfusionMatrix predictionMatrix;
            public ConfusionMatrix randomMatrix;
            public ConfusionMatrix customMatrix;

            public ModelPackage package;
            public string csvfile;

            public bool success;
        }

        private bool isContextValid() => this.data?.context?.model != null && Utils.classExists<Model>(this.data.context.model);


        public override Run spawnRun()
        {
            var run = base.spawnRun();
            if (run == null)
                throw new Fail("Base Spawn fail");

            if (this.isContextValid()==false)
                throw new Fail("No valid model");

            var assets = this.popAssets();
            if (assets == null || assets.Count==0)
                throw new Fail("No assets found");

            return Run.spawn(this, assets.ToSymbols(), new Params()
            {
            });
 
        }

        async public override Task<bool> executeRun(Run pRun)
        {
            if (await base.executeRun(pRun) == false)
                throw new Fail("Base run failed");

            if (this.isContextValid()==false)
                throw new Fail("No model to execute");

            this.run = pRun;

            this.run.progress = 0;

            this.speed = new Speed(3);

            this.assets = await getAssetsFrom(pRun);            

            this.exitOnFinished = true;

            
            await this.start(pRun);             

            return true;
        }


        private bool explore(Pad pP)
        {
            Log.debug("FABRIC", "Exploring (" + this.labeling.describeVars(pP) + ")");

            this.current.model.setVarsFromParams(pP.parms);
            this.current.signature = (this.current.model as Model).getVarSignature(false, Fabric.STAGE.FEATUREBUILDER, Fabric.STAGE.LABELING, Fabric.STAGE.ML, Fabric.STAGE.SIMULATION);

            var simwrapper = new ExchangeSimulator(this.run, this.current.model as ISimulatable);

      // FXTODO      current.setDataSet(true);
            this.runStart = Cramos.RealNow();

            try
            {
                if (this.current.parms.simonly == false)
                {
                    this.stage = STAGE.FEATUREBUILDER;
                    (this.current.model as MLModel).inTrainingMode = true;

                    using (var c = crono.start("FEATURESBUILDER"))
                    {
                        if (this.featuresBuilder.start(this.current) == null)
                            throw new Exception("Couldn't execute feature set building on Fabric in run (" + Cramos.get().getRunID() + ")");

                        //this.run.run = (long)c.getRuntime().TotalSeconds;
                    }

                    if (this.labeling.isAllowed(pP))
                    {
                        this.stage = STAGE.LABELING;
                        var result = this.labeling.start(pP);

                        current.probe.datapoints = current.dataset.Count;

                        if (result == false)
                            throw new Exception("\"Invalid label distribution\"");
                    }

                    this.notifyProgress(1);

                    if (ml.isAllowed(pP))
                    {
                        this.stage = STAGE.ML;
                        pP.success = this.ml.start(pP);

                        this.notifyProgress(1);
                    }
                }

                if (sim.isAllowed(pP))
                {
                    this.stage = STAGE.SIMULATION;
                    this.sim.start(pP);
                    this.notifyProgress(1);
                }


                if (pP.model.processor!=null)
                {
                    if (pP.parms.postprocess)
                    {

                        Log.info("FABRIC", "Found postprocessor (" + pP.model.processor.Name + ")");

                        var processor = Activator.CreateInstance(pP.model.processor, pP) as IPostProcessor;

                        if (processor == null || processor.Process() == false)
                            throw new Exception("Failed postprocessing with (" + pP.model.processor.Name + ")");
                    } else
                        Log.info("FABRIC", "Found postprocessor (" + pP.model.processor.Name + ") but disabled through parms");
                }

                

            } catch     (Exception e) {

                pP.probe.mlaccuracy = -1;
                pP.probe.kpi = -1;
                pP.probe.details = "ERROR: " + e.Message;
                Log.error("FABRIC", "!!!! Stopped Fabric due to: " + e.Message);

            } finally {

                pP.probe.runtime = (long)(Cramos.RealNow() - this.runStart).TotalSeconds;
                pP.probe.save();

                this.stage = STAGE.FINISHED;
                Log.info("FABRIC", "Fabric run (" + Cramos.get().getRunID() + ") finished officialy");
            }

            

            return true;
        }
     
        public void feedProgress()
        {
            this.sim.feedProgress();
        }

        async public Task<bool> start(Run pRun)
        {

            long runtime = 0;

            this.featuresBuilder = new ModelFeeder(this);
            this.labeling = new Labeling(this);
            this.ml = new ML(this);
            this.sim = new FabricSim(this);
            this.current = new Pad() {  parms = pRun.context, model = this.spawn<IFeatureModel>(pRun.context) };
            this.cramos.setMute(false);

            this.current.probe = new Probe()
            {
                id = Cramos.get().getRunID(),
                scanid = current.parms.masterid ?? 0,
                coverage = 0,
                created = Cramos.RealNow(),
                datapoints = 0,
                hyperparms = current.parms.describeVars(),
                model = current.model.GetType().Name,
                parameters = current.parms,
                runtime = runtime,
            };

            this.current.probe.save();

            using (var c = crono.start("EXPLORATION"))
            {
                this.expectedStages = 1; // Featurebuilder

                if (this.labeling.isAllowed(this.current) && this.current.parms.labeling)
                    expectedStages++;

                if (ml.isAllowed(this.current))
                    expectedStages++;

                if (sim.isAllowed(this.current))
                    expectedStages++;

                this.explore(current);
            }
            

            this.setRunProgress(1, 0);

            //  this.notifyProgress(STAGE.FINISHED, 1, true);

            Log.info("FABIC", "Scan and Model sweep for run (" + this.run.id + ") finished");

            return true;
        }

        protected T spawn<T>(Params pP) where T : class, IFeatureModel, IModel
        {
            var model = Utils.getInstance<T>(pP.model);

            if (model == null)
                throw new Fail("Model (" + pP.mode + ") doesn't support MachineLearning");

            model.policy = new AssetPolicy(pP.workitems);
            model.parms = pP;
            model.setVarsFromParams(pP);

         
            return model;
        }


        public override bool receiveUpdate(iUpdate pUpdate)
        {
            if (base.receiveUpdate(pUpdate) == false)
                return false;

            if (pUpdate is SpoolProgressUpdate)
            {
                var update = (pUpdate as SpoolProgressUpdate);
                this.notifyProgress(update.progress, 0);                
            }

/*            if (this.featuresBuilder!=null)
                this.featuresBuilder.receiveUpdate(pUpdate);*/


            return true;
        }
        
        public void notifyProgress(double pProgress, long pDataPoints=0, bool pForceSend=false)
        {
            //  var progress = ((double)this.stage / (double)this.expectedStages)progress
            var progress = pProgress;

            this.setRunProgress(progress, pDataPoints);

            this.current.probe.runtime = (long) (Cramos.RealNow() - this.runStart).TotalSeconds;
            this.current.probe.save();

            if (pForceSend || lastNotification.HasValue == false || (Cramos.RealNow() - lastNotification.Value).TotalSeconds > UPDATE_NOTIFICATION_INTERVAL)
            {
//                Log.info("FABRIC", "Fabric in stage (" + pStage + ") progressed to (" + pProgress.Percent() + ") leading to overall progress (" + progress.Percent() + ")"); Log.debug("FABRIC", "Fabric in stage (" + pStage + ") progressed to (" + pProgress.Percent() + ") with overall progress (" + progress.Percent() + ")");
                //                Log.debug("FABRIC", "Fabric in stage (" + pStage + ") progressed to (" + pProgress.Percent() + ") leading to overall progress (" + progress.Percent() + ")");

                Bus.notify(new RunUpdate(RunUpdate.STATE.UPDATE, this.run));
                lastNotification = Cramos.RealNow();
            }
        }

        public override bool runFinished(Run pRun)
        {
            if (base.runFinished(pRun) == false)
                return false;

            return true;
        }

        public override void reportProgress()
        {
            //this.run.progress = this.pipeline.progress;
            base.reportProgress();
        }

        public static Plan spawn(Params pParams = null)
        {
            return Plan.spawn<Fabric>(pParams.cloneAndMerge(new Params()
            {
            }));
        }


        /*

        async public override Task<string> getDescription()
        {
            if (this.pipeline == null)
                return "Fabric initializing";

            return "Fabric with current state ("+(await this.pipeline.getProgressDescription())+")";
        }*/

    }
}
