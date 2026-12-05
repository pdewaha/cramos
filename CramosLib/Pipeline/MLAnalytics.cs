using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class MLAnalytics
    {
        private MLClassificationModel classificationModel;
        private MLModel model => this.pad.model as MLModel;
        private Trainer trainer;
        private Random rnd;
        private bool isClassifier => this.predictor.isClassifer;
        private Fabric.Pad pad;
        private IPrediction predictor;

        private RunningStats customError;
        private RunningStats randomError;

        public MLAnalytics(Fabric.Pad pPad, IPrediction pPredictor, Trainer pTrainer) 
        {

            this.pad = pPad;
            this.trainer = pTrainer;
            this.pad.predictionsAnalysis = new Histogram(); 
            this.customError = new RunningStats();
            this.randomError = new RunningStats();
            this.rnd = new Random((int)Cramos.Now().Millisecond);
            this.classificationModel = pPad.model as MLClassificationModel;
            this.predictor = pPredictor ?? pTrainer.getWrappedPredictor();
        }

        public void process()
        {

            if (trainer != null)
            {
                this.pad.probe.features = trainer.getFeatureImportanceAsString() ?? "<NOT SPECIFIED>";
                this.pad.probe.testsize = trainer.TestSize;
                this.pad.probe.trainsize = trainer.TrainSize ;
                this.pad.probe.details = trainer.testDetails ?? "<NOT SPECIFIED>";
                this.pad.probe.mlerror = trainer.testError;
                this.pad.probe.mlaccuracy = 1 - trainer.testError;
                this.pad.probe.trainer = trainer.GetType().Name;
            } else
            {
                this.pad.probe.trainer = (this.pad.model as MLModel).trainer.Name;
            }

            this.pad.probe.coverage = 1d;
            this.pad.probe.finished = Cramos.RealNow();
        
            this.calculateDatasetPredictions();

            if (this.isClassifier)
                this.processForClassification();
            else
                this.processForRegression();

            this.pad.probe.save();
        }

      
        private void processForRegression()
        {
            /*
            for (long i = 0; i < this.model.dataset.Size; i++)
            {
                ref var dp = ref this.model.dataset.data[i];

                var result = this.trainer.predict(dp.Features);

                dp.certainty = result.certainty;
                dp.prediction = result.prediction;

                this.pad.predictionsAnalysis.push(dp.prediction);

               /* var error = this.model.customFitnessCallback(ref dp);

                if (double.IsNaN(error) == false)
                    this.customError.Push(error);*/

            //}*/
            

        }

        private void processForClassification()
        {
            this.pad.predictionMatrix = new ConfusionMatrix(this.classificationModel.CLASSES);
            this.pad.randomMatrix = new ConfusionMatrix(this.classificationModel.CLASSES);

 
            for (long i = 0; i < this.pad.dataset.Count; i++)
            {
                ref var dp = ref this.pad.dataset.datapoints[i];

                if (dp.trainingdata>0)
                    continue;                

                this.pad.predictionMatrix.IncrementValue(dp.label.label, dp.label.prediction);

                var rv = (int)rnd.Next((int)this.pad.labelAnalysis.stats.Minimum, (int)this.pad.labelAnalysis.stats.Maximum+1);

                this.pad.randomMatrix.IncrementValue(dp.label.label, rv);           
            }


            

            this.pad.randomMatrix = this.classificationModel.adjustConfusionMatrix(this.pad.randomMatrix);
            this.pad.probe.rndfitness = this.pad.randomMatrix.Hits - this.pad.randomMatrix.Misses;

            this.pad.probe.rndaccuracy = this.pad.randomMatrix.Accuracy;
            this.pad.probe.rndavgf1 = this.pad.randomMatrix.MacroAverageF1Score();
            this.pad.probe.rndcfmatrix = this.pad.randomMatrix.ToString();

            this.pad.probe.predictionaccuracy = this.pad.predictionMatrix.Accuracy;
            this.pad.probe.predictionavgf1 = this.pad.predictionMatrix.MacroAverageF1Score();
            this.pad.probe.predictioncfmatrix = this.pad.predictionMatrix.ToString();

            // custom matrix contains = probability matrix @ specified certainty level
            this.pad.customMatrix = this.processProbabilities();
            this.pad.probe.caccuracy = this.pad.customMatrix.Accuracy;
            this.pad.probe.cpredictions = this.pad.customMatrix.Total;
            this.pad.probe.cfitness = this.pad.customMatrix.Hits - this.pad.customMatrix.Misses;

            this.pad.probe.cavgf1 = this.pad.customMatrix.MacroAverageF1Score();
            this.pad.probe.ccfmatrix = this.pad.customMatrix.ToString();           
        }

        private ConfusionMatrix processProbabilities()
        {            
            var certainty = this.classificationModel.certainty;

            Log.info("ML", "Calculating certainties, with a default model threshold of ("+certainty+")");

            var cfs = new List<ConfusionMatrix>();
            for (int i = 0; i <= 9; i++)
                cfs.Add(new ConfusionMatrix(this.classificationModel.CLASSES));

            for (long i = 0; i < this.pad.dataset.Count; i++)
            {
                ref var dp = ref this.pad.dataset.datapoints[i];
                
                if (dp.trainingdata > 0)
                    continue;


                for (var k = 0; k <= 9; k++)
                {
                    if (dp.label.certainty >= (k/10d))
                        cfs[k].IncrementValue(dp.label.label, dp.label.prediction);
                }
            }

            for (int i = 0; i <= 9; i++)
                cfs[i] = this.classificationModel.adjustConfusionMatrix(cfs[i]);

            var matrix = cfs.Select((cf, i) => (i * 10).ToString().PadLeft(3) + "%".PadRight(15)+"Accuracy: "+cf.Accuracy.Percent(2).PadRight(10)+" Total: "+cf.Total);

            this.pad.probe.certaintymatrix = String.Join("\n", matrix);
            this.pad.probe.certainty = certainty;

            return cfs[Math.Min((int)(certainty*10), 9)];
        }


        public void calculateDatasetPredictions()
        {

            this.pad.probe.rndfitness = 0;

            for (long i = 0; i < this.model.dataset.Count; i++)
            {
                ref var dp = ref this.model.dataset.datapoints[i];

                var result = this.predictor.score(dp.features);

                dp.label.certainty = (float) result.certainty;
                dp.label.prediction = (float) result.prediction;


                ///Log.console("PRED " + dp.prediction + " @ cert " + dp.certainty);


                this.pad.predictionsAnalysis.push(dp.label.prediction);
            }


            this.pad.probe.predictionmean = this.pad.predictionsAnalysis.stats.Mean;
            this.pad.probe.predictionstd = this.pad.predictionsAnalysis.stats.StandardDeviation;
            this.pad.probe.predictionmax = this.pad.predictionsAnalysis.stats.Maximum;
            this.pad.probe.predictionmin = this.pad.predictionsAnalysis.stats.Minimum;

            this.pad.probe.cerrorsum = this.customError._sum;
            this.pad.probe.cerrormean = this.customError.Mean;
            this.pad.probe.cerrorstd = this.customError.StandardDeviation;
            this.pad.probe.cerrorcount = this.customError.Count;

            this.pad.probe.validatedscore = this.model.customValidation(this.model.dataset, (this.model as GenericMLModel).certainty);
        }

        /*
       private double validateCustomAccuracy(MLModel pModel)
       {

           if (errorFunctionModel != null)
           {
               var result = errorFunctionModel.customValidation(pModel.dataset);
               if (result.HasValue)
               {

                   var total = (double)result.Value.hits + result.Value.misses;
                   var accuracy = (double)result.Value.hits / (double)total;

                   Log.info("ML", "Custom validation accuracy: " + accuracy.Percent(2));

                   return accuracy;
               }
           }

           return double.NaN;
       }
       /*
       private void probeAccuracies(MLModel pModel, Trainer pTrainer)
       {

           if (errorFunctionModel == null)
               return;

           this.customError = new RunningStats();

           using (var c = crono.start("AccuracyTesting)"))
           {

                   // Test Custom Accuracy
                   for (long i = 0; i < pModel.dataset.Size; i++)
                   {
                       ref var dp = ref pModel.dataset.data[i];

                       dp.cerror = errorFunctionModel.errorfunction(ref dp);
                       this.customError.Push(dp.cerror);

                       var tmp = dp.prediction;

                       dp.prediction = rnd.Next((int)this.pad.predictionsAnalysis.stats.Minimum, (int)this.pad.predictionsAnalysis.stats.Maximum);

                       if (pTrainer.GetType() == typeof(RFClassification))
                           dp.prediction = Math.Round(dp.prediction);

                       randomError.Push(errorFunctionModel.errorfunction(ref dp));

                       dp.prediction = tmp;
                   }

                   for (long i = 0; i < pModel.dataset.Size; i++)
                   {
                       ref var dp = ref pModel.dataset.data[i];

                       var tmp = dp.prediction;

                       dp.prediction = rnd.Next((int)this.pad.predictionsAnalysis.stats.Minimum, (int)this.pad.predictionsAnalysis.stats.Maximum);

                       if (pTrainer.isClassifer())
                           dp.prediction = Math.Round(dp.prediction);

                       randomError.Push(errorFunctionModel.errorfunction(ref dp));

                       dp.prediction = tmp;
                   }



               Log.info("ML", "Filled predictions in (" + c.getPrettyRuntime() + ")");

           }
       }

       */



    }
}
