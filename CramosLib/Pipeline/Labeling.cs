using Google.Protobuf.Reflection;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.ML;
using Microsoft.ML.AutoML;
using Microsoft.ML.Data;
using NumSharp.Utilities;
using SharpLearning.GradientBoost.Learners;
using SharpLearning.GradientBoost.Models;
using SharpLearning.Optimization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Contexts;
using TorchSharp.Utils;
using static Cramos.Features;
using static TorchSharp.torch.distributions.transforms;

namespace Cramos
{
    public class Labeling  
    {

        Fabric fabric;
        public Labeling(Fabric pFabric) : base()
        {
            this.fabric = pFabric;
        }

        public bool isAllowed(Fabric.Pad pP) => pP.model.getLabelEngine() != null && pP.parms.labeling && pP.parms.simonly==false;

 
    
        public bool start(Fabric.Pad pP)
        {
            try
            {

                var model = pP.model;

                Log.debug("FEATURES", "Starting Labeling with variables\n" + pP.parms.dumpContext(true, false));

                //this.lamp = new LabelLamp(model.getLabelEngine(), pJob.parameters.getDuration(), 50);

                using (var c = crono.start("Labeling"))
                {
                    var lengine = model.getLabelEngine();
                    lengine.setFeatureDataset(pP.dataset);
                    var dataset = pP.dataset;

                    if (lengine != null)
                    {
                       // pP.dataset.initLabelContext(1); // FXTODO, when we get more than 1

                        Log.info("LABELING", "Started labeling on (" + model.GetType().Name + ") over dataset size (" + (dataset?.Count ?? 0) + ")");

                        lengine.Classify((a,b)=> { this.fabric.notifyProgress(a, b, false); return true; });

                        var dsr = new DataSetReducer(lengine.labelAnalysis, dataset);
                        pP.dataset.setReducer(dsr);

                        //dsr.execute(pP.parms.rebalance);



                        if (dataset.Count == 0)
                            return this.bailOut(pP, "!!!!!! After reduction ²of dataset, no more elements left, labeling engine wrong?");

                        //this.analyze(pJob);

                        if (pP.parms.output != null && (pP.model is MLModel == false))
                        {
                            (new FeatureWriter()).writeInventory(pP);
                        }

                        pP.probe.labelmean = lengine.labelAnalysis.stats.Mean;
                        pP.probe.labelstd = lengine.labelAnalysis.stats.StandardDeviation;
                        pP.probe.labels = lengine.labelAnalysis.stats.Count;

                        if (pP.model is MLClassificationModel)
                            pP.probe.labelclasses = (pP.model as MLClassificationModel).CLASSES.Length;
                        else
                            pP.probe.labelclasses = lengine.labelAnalysis.Count();

                        pP.labelAnalysis = lengine.labelAnalysis;
                        pP.distanceAnalysis = lengine.distanceAnalysis;


                        Log.info("LABELING", "Labeling distribution");

                        pP.labelAnalysis.showDistributionGraph();
                         
                        if ((pP.model is MLModel == false))
                            pP.probe.finished = Cramos.RealNow();

                        if (pP.labelAnalysis.isUnbalanced(Settings.UNBALANCED_LABEL_THRESHOLD))
                            return this.bailOut(pP, "Labeling unbalanced, breaking");
                        
                        pP.probe.save();

                        Log.info("LABELING", "Labeling on (" + model.GetType().Name + ") took (" + c.getPrettyRuntime() + ") over dataset size (" + (dataset?.Count ?? 0) + ") with ("+lengine.labelAnalysis.Count()+") histogram size, with mean ("+lengine.labelAnalysis.stats.Mean+") and std ("+lengine.labelAnalysis.stats.StandardDeviation+")");
                    }
                    else
                        Log.debug("LABELING", "No labeling done, as not provided by model (" + model.GetType().Name + ")");
                }            

            }
            catch (Exception ex)
            {
                Log.error("ML", "Error during labeling routines (" + ex.Message + ")");
                return false;
            }

            return true;
        }

        private bool bailOut(Fabric.Pad pP, string pMessage)
        {

            Log.warning("LABELING", "#########################################################");
            Log.warning("LABELING", "Error during labeling routine: " + pMessage);
            Log.warning("LABELING", "#########################################################");

            pP.probe.cpredictions = 0;
            pP.probe.caccuracy = double.NaN;
            pP.probe.cfitness = double.NaN;
            pP.probe.netpnl = double.NaN;
            
            throw new Exception(pMessage);
        }

        public string describeVars(Fabric.Pad pP) 
        {
            return pP.parms.describeVars(this.getDimensions(pP.parms));
        }


        /*
        public override void analyze(Job pJob)
        {
            var result = this.lamp.evaluate(pJob, this.scan.progress);

            if (this.scan.progress < 1 && result.opinion == LampLight.OPINION.BREAK)
            {
                Log.info("ML", "Breaking current ML or LabelOps as lamplight thinks it is useless");
                this.scan.stopOperations();
            }
        }*/

        public string[] getDimensions(Params pP)
        {
            var result = new List<string>(new string[] { });
            var model  = Utils.getInstance<IFeatureModel>(pP.model);
            if (model != null)
                result.AddRange(model.getDimensions(Fabric.STAGE.LABELING));

            return result.ToArray();
        }
    }
}
