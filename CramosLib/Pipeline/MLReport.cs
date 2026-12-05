using Microsoft.ML.Tokenizers;
using Microsoft.ML.TorchSharp.Roberta;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Framework.Pipeline
{
    public class MLReport
    {

        private Probe probe;
        private Fabric.Pad pad;

        public MLReport(Fabric.Pad pPad)
        {
            this.pad = pPad;
            this.probe = pPad.probe;            
        }


        public void show(crono pDuration, IPrediction pPredictor, Trainer pTrainer)
        {

            var report = this.probe.details;

            if (report==null || report.Split('\n').Count() > 12)
                report = "Can't display detailed report";
            else
                report = "Dimensions too height ("+ report.Split('\n').Count() + ") to reflect on detailed report (e.g. confusion matrix)";


            Log.info("ML", "###########################################################################################################################################");
            Log.info("ML", "Finished Model of type (" + pPredictor.getModelType().Name + ") of and took (" + pDuration.getPrettyRuntime() + ")");
            Log.info("ML", "Parameters: " + this.pad.parms.describe()+"\n");
            Log.info("ML", "");
            Log.info("ML", "Training size: "+this.probe.trainsize+"\tTestSize: " +this.probe.testsize+"\tValidation size "+this.probe.validationsize);


            var mem = Utils.memPretty(DataPoint.getSize(this.pad.dataset.names.Count())*this.probe.datapoints);

            Log.info("ML", "Size of datastructure ("+mem+") with (" + this.probe.datapoints+") datapoints");            

            Log.info("ML", "--- Model Parameters ----------------------------------------------------------------------------------------------------------------------");
            Log.info("ML", "");

            /*if (pTrainer!=null)
                Log.info("ML", pTrainer.explain(pTrainer.properties));*/

            Log.info("ML", "");
            Log.info("ML", "--- LABELS --------------------------------------------------------------------------------------------------------------------------------");
            Log.info("ML", "");

            Log.info("ML", "Label categories: " + this.pad.labelAnalysis.Count());
            Log.info("ML", "Labels: [" + String.Join(',', this.pad.labelAnalysis.getCategories()) + "]");
            
            Log.info("ML", "Label Mean: " + this.probe.labelmean.R(2) + " Std: " + this.probe.labelstd.R(2));
            Log.info("ML", "Label Min: " + this.pad.labelAnalysis.stats.Minimum.R(2) + " Max: " + this.pad.labelAnalysis.stats.Maximum.R(2));
            Log.info("ML", "");
            Log.info("ML", "Label Distance (ms) Mean: " + this.pad.distanceAnalysis.stats.Mean.R(2) + " Std: " + this.pad.distanceAnalysis.stats.StandardDeviation.R(2));
            Log.info("ML", "Label Distance (ms) Min: " + this.pad.distanceAnalysis.stats.Minimum.R(2) + " Max: " + this.pad.distanceAnalysis.stats.Maximum.R(2));
            Log.info("ML", "");

            this.pad.labelAnalysis.showDistributionGraph();

            Log.info("ML", "");

            Log.info("ML", "--- PREDICTIONS ---------------------------------------------------------------------------------------------------------------------------");
            Log.info("ML", "");
            Log.info("ML", "Prediction is the model output when tested, this serves only as descriptive statistics\n");

            Log.info("ML", "Prediction categories: " + this.pad.predictionsAnalysis.Count());
            Log.info("ML", "Predictions: [" + String.Join(',', this.pad.predictionsAnalysis.getCategories()) + "]");

            Log.info("ML", "Prediction Mean: " + this.probe.predictionmean + " Std: " + this.probe.predictionstd);
            Log.info("ML", "Prediction Min: " + this.probe.predictionmin + " Max: " + this.probe.predictionmax);


            Log.info("ML", "");

            this.pad.predictionsAnalysis.showDistributionGraph();

            Log.info("ML", "");

         


            Log.info("ML", "--- ML ACCURACIES -------------------------------------------------------------------------------------------------------------------------");
            Log.info("ML", "");
            Log.info("ML", "ML Accuracy: " + this.probe.mlaccuracy.Percent(2) + " <<<<<-----------");
            Log.info("ML", "");

            Log.info("ML", "Detailed report\n");
            Log.info("ML", "\n\n"+report + "\n");
            Log.info("ML", "");

            Log.info("ML", "Total prediction matrix with accuracy "+this.probe.predictionaccuracy.Percent(2));            


            Log.info("ML", "Total prediction matrix with AvgF1 " + this.probe.predictionavgf1);

            if (this.probe.predictioncfmatrix != null)
            {     
                Log.info("ML", "\n"+this.probe.predictioncfmatrix);
            }

            Log.info("ML", "--- CUSTOM ACCURACIES ---------------------------------------------------------------------------------------------------------------------");
            Log.info("ML", "");
            Log.info("ML", "Custom Accuracy: " + this.probe.caccuracy.Percent(2) + " <<<<<-----------");
            Log.info("ML", "Custom threshold: " + this.probe.certainty);
            Log.info("ML", "Custom fitness:".PadRight(30) + this.probe.cfitness.R());
            Log.info("ML", "Custom AvgF1: " + this.probe.cavgf1);

            if (this.probe.ccfmatrix != null)
            {
                Log.info("ML", "\n" + this.probe.ccfmatrix);
            }

            Log.info("ML", "Certainty based results: \n" + this.probe.certaintymatrix);

            Log.info("ML", "");
            Log.info("ML", "Custom Error Sum: " + this.probe.cerrorsum + " Count: " + this.probe.cerrorcount);
            Log.info("ML", "Custom Error Mean: " + this.probe.cerrormean + " STD: " + this.probe.cerrorstd);
            

            Log.info("ML", "");

            Log.info("ML", "Random Prediction Accuracy: " + this.probe.rndaccuracy.Percent(2));
            Log.info("ML", "Random Prediction AvgF1: " + this.probe.rndavgf1);
            Log.info("ML", "Random Prediction fitness: " + this.probe.rndfitness);
            /*
            if (this.probe.rndcfmatrix != null)
            { 
                Log.info("ML", "\n" + this.probe.rndcfmatrix);
            }
            */
            Log.info("ML", "");


            if (pTrainer != null)
            {
                Log.info("ML", "--- FEATURES ------------------------------------------------------------------------------------------------------------------------------");
                Log.info("ML", "");
                Log.info("ML", "Important Features in regression, starting with the best\n");

                foreach (var item in pTrainer.getFeatureImportance().OrderByDescending(x => x.Value))
                {
                    Log.info("ML", item.Key.PadRight(30) + "" + item.Value.R());
                }

                Log.info("ML", "");
                //Log.info("ML", "\n" + this.probe.features + "\n");

            }

            Log.info("ML", "--- CONCLUSION ------------------------------------------------------------------------------------------------------------------------------");


            Log.info("ML", "Model type ["+this.probe.model+"] with ["+this.probe.trainer+"] using split method: [" + this.probe.parameters.getSplitMethod()+"]");

            if (this.pad.parms.validateonly || this.pad.parms.learnonly)
                this.pad.probe.calculateMLKPI();

            var predictions = ((double)this.pad.probe.cpredictions) / (this.pad.parms.stop.Value - this.pad.parms.start.Value).TotalDays;

            
            if (predictions < Settings.MINIMUM_PREDICTIONS_PER_DAY_TO_QUALIFY)                 
                throw new Exception("Under predicting model of predictions (" + predictions.R(2) + ") daily");
            

            this.pad.probe.buildConclusion();

            var better = (this.probe.caccuracy / this.probe.rndaccuracy) - 1;

            Log.info("ML", "");            
            Log.info("ML", "ML Accuracy:".PadRight(30) + this.probe.mlaccuracy.Percent(2));
            Log.info("ML", "Custom Accuracy:".PadRight(30) + this.probe.caccuracy.Percent(2)+"\t@ "+this.probe.certainty.Percent(0));
            Log.info("ML", "Custom fitness:".PadRight(30) + this.probe.cfitness.R());
            Log.info("ML", "");

            Log.info("ML", "");
            if (double.IsNaN(this.probe.validatedscore) == false)
            {
                Log.info("ML", "Custom Validated Accuracy:".PadRight(30) + this.probe.validatedscore.Percent(2)+"\t@ "+this.probe.certainty.Percent(0));

                Log.info("ML", "");

            }

            Log.info("ML", "Random Accuracy:".PadRight(30) + this.probe.rndaccuracy.Percent(2));
            Log.info("ML", "Random fitness:".PadRight(30) + this.probe.rndfitness.R());
            Log.info("ML", "");
            Log.info("ML", "Accuracy vs Random Ratio:".PadRight(30) + better.Percent(2));
            Log.info("ML", "");

  
            if (this.probe.cfitness < 0)
                Log.info("ML", "Model failed based on custom error, which is negative, thus more loss");


            Log.info("ML", "--- DEBUG ----------------------------------------------------------------------------------------------------------------------------------");

            Log.console("WHOLE PRED MATRIX\n"+this.pad.predictionMatrix.ToString());
            Log.console("COLLAPSED PRED MATRIX\n" + (this.pad.model as MLClassificationModel).adjustConfusionMatrix(this.pad.predictionMatrix).ToString());

            Log.info("ML", "\n###########################################################################################################################################");
        }

      
         
    }
}
