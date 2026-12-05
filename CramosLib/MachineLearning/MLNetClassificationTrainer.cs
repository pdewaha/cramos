using CommandLine;
using Cramos.Commands;
using ICSharpCode.SharpZipLib.GZip;
using Microsoft.ML;
using Microsoft.ML.AutoML;
using Microsoft.ML.Data;
using Microsoft.ML.Tokenizers;
using Npgsql.Replication.PgOutput.Messages;
using SharpLearning.Common.Interfaces;
using SharpLearning.Containers.Matrices;
using SharpLearning.CrossValidation.TrainingTestSplitters;
using SharpLearning.DecisionTrees.Learners;
using SharpLearning.GradientBoost.Models;
using SharpLearning.InputOutput.Serialization;
using SharpLearning.Metrics.Classification;
using SharpLearning.Metrics.Regression;
using SharpLearning.Optimization;
using SharpLearning.RandomForest.Learners;
using SharpLearning.RandomForest.Models;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Contexts;
using Tensorflow.Keras.Engine;
using Terminal.Gui;
using static Cramos.IPrediction;
using static Cramos.ML;
using static TorchSharp.torch.utils;

namespace Cramos
{
     
    abstract public class MLNetClassificationTrainer : Trainer 
    {
        protected MLContext mlc;
        private DataViewWrapper dvw;
        private ITransformer model;
        private DataViewWrapper.MLDataPoint tmp;
        private PredictionEngine<DataViewWrapper.MLDataPoint, DataViewWrapper.LocalPrediction> predictor;
        private DataViewSchema schema;
     

        public override long TestSize => this.mlDataSet.Count;

        public override long TrainSize => this.mlDataSet.Count;

        public MLNetClassificationTrainer()
        {
            this.mlc = new MLContext();
        } 

        public MLNetClassificationTrainer(IFeatureDataSet pDS) : base(pDS)
        {
            this.mlc = new MLContext();
            this.tmp = new DataViewWrapper.MLDataPoint() { features = new double[pDS.getFeatureNames().Length] };

        }

        abstract public ITransformer getTransformer(IDataView pData);

        public override object getSerializablePredictor()
        {
            byte[] output = null;
            using (var memoryStream = new MemoryStream())
            {
                this.mlc.Model.Save(this.model, this.schema, memoryStream);
                output = memoryStream.ToArray();
            }
            return new ModelWrapper.SaveStruct()
            {
                mlNetTransformer = output,
                type = 5
            };            
        }



        public override IPrediction getWrappedPredictor() => new ModelWrapper(this.predictor);        

        public override IPrediction.Prediction predict(ArraySegment<double> p)
        {
            tmp.from(ModelUtils.ToFlatArray(p));
            
            return this.predictor.Predict(tmp).normalize();
        }



        // Actual deep learning
        public override double start(double[] p)
        {
            var split = (this.mlDataSet as MLDataSet).split(Settings.ML_LIB_TRAINING_PERCENTAGE, MLDataSet.SPLIT.SHUFFLE);

            var trainData = split.training.toMLNET();

            this.schema = trainData.Schema;

            model = this.getTransformer(trainData);

            this.predictor = mlc.Model.CreatePredictionEngine<DataViewWrapper.MLDataPoint, DataViewWrapper.LocalPrediction>(model, this.schema);

            var predictions = model.Transform(split.testing.toMLNET());

            this.showPredictionDistribution();

            var metrics = this.mlc.MulticlassClassification.Evaluate(predictions, "Label", "Score");

            var confusionMatrix = metrics.ConfusionMatrix;
            var classNames = confusionMatrix.PerClassPrecision.Count;

            if ((this.mlDataSet as MLDataSet).classSize!=0)
            {
                var cfm = new ConfusionMatrix((this.mlDataSet as MLDataSet).getClasses());

                for (int i = 0; i < classNames; i++)
                    for (int j = 0; j < classNames; j++)
                        cfm.IncrementValue(i, j, (int)confusionMatrix.Counts[i][j]);


                Log.info("MCLR", "My confusion matrix accuracy: " + cfm.Accuracy);
                Log.info("MCLR", "\n"+cfm.ToString(null));
            }

            this.testError = 1-metrics.MicroAccuracy;

            Log.info("MCLR", $"Macro Accuracy: {metrics.MacroAccuracy}");
            Log.info("MCLR", $"Micro Accuracy: {metrics.MicroAccuracy}");
            Log.info("MCLR", $"Log Loss: {metrics.LogLoss}");


        //    Log.info("MCLR", metrics.ConfusionMatrix.GetFormattedConfusionTable());

            return metrics.MicroAccuracy; // closest to confusion matrix accuracy.
        }

        private void showPredictionDistribution()
        {
            Log.info("MCLR", "Model predicted with following distribution");

            var h = new Histogram();

            for (long i = 0; i < this.mlDataSet.Count; i++)
            {
                var result = this.predict(this.mlDataSet[i].features);

                if (double.IsNaN(result.prediction) == false)
                    h.push(result.prediction);
                
            }

            h.showDistributionGraph();

        }

        public override void prepare(MLModel pMLModel)
        {
            base.prepare(pMLModel);
        }


        // Find good hyperparms, not implement here
        public override OptimizerResult scan(int pIterations, Action<double, double> pProgress)
        {
            return new OptimizerResult(new double[0], 0);
        }

        public override Dictionary<string, double> getFeatureImportance()
        {
            return new Dictionary<string, double>();
        }


        public override string explain(double[] pProp)
        {
            return "Properties: " + string.Join(", ", pProp.Select(x => x.ToString()));
        }
    }
}
