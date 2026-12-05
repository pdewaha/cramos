using CommandLine;
using Cramos.Commands;
using GDS.Extensions.ReflectionExtensions;
using ICSharpCode.SharpZipLib.GZip;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.ML.Tokenizers;
using Microsoft.ML.TorchSharp.Roberta;
using Npgsql.Replication.PgOutput.Messages;
using SharpLearning.Common.Interfaces;
using SharpLearning.Containers;
using SharpLearning.Containers.Matrices;
using SharpLearning.CrossValidation.TrainingTestSplitters;
using SharpLearning.DecisionTrees.Learners;
using SharpLearning.DecisionTrees.Models;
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
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Keras.Engine;
using Terminal.Gui;
using static Cramos.ML;
using static Cramos.Trainer;
using static Plotly.NET.StyleParam.LinearAxisId;

namespace Cramos
{

    // https://github.com/mdabros/SharpLearning/wiki/hyperparameter-tuning

    abstract public class SharpLearningTrainer<T> : Trainer where T : class, IPredictorModel<double>, IPredictor<double>, IModelVariableImportance
    {
        protected F64Matrix features;
        protected double[] labels;

        public double[] properties;
        public TrainingTestSetSplit split;

        public override long TestSize => this.split.TestSet.Targets.Count();
        public override long TrainSize => this.split.TrainingSet.Targets.Count();

        protected Dictionary<string, int> nameToIndex => this.names.Select((s, index) => new { s, index }).ToDictionary(x => x.s, x => x.index);

        protected ObservationTargetSet trainSet => split.TrainingSet;
        protected ObservationTargetSet testSet => split.TestSet;

        protected T model;

        public double testError;
        public string testDetails;

        public SharpLearningTrainer()
        {

        }

        public SharpLearningTrainer(IFeatureDataSet pDS) : base(pDS)
        {
            Log.info("SharpLearning", "Splitting dataset");

        }



        public override object getSerializablePredictor() => this.model;
        
        public override IPrediction getWrappedPredictor() => new ModelWrapper(this.model); 

        //public override Object getPredictor() => this.model;

        public override OptimizerResult scan(int pIterations, Action<double, double> pProgress)
        { 
            try
            {

                (this.features, this.labels) = (this.mlDataSet as MLDataSet).toSharpLearning(true);

                var splitter = new NoShuffleTrainingTestIndexSplitter<double>(trainingPercentage: Settings.ML_LIB_TRAINING_PERCENTAGE);

                this.split = splitter.SplitSet(this.features, this.labels);

                //var optimizer = new ParticleSwarmOptimizer(pP, maxIterations: pIterations);

                var optimizer = new RandomSearchOptimizer(this.getParameters(this.names.Length), iterations: pIterations, runParallel: false);

                this.progressCallback = pProgress;
                this.iterations = 0;
                this.totalIterations = pIterations;

                var size = this.split.TrainingSet.Observations.RowCount;

                if (size < Settings.MIN_TRAINING_SIZE)
                    throw new Exception("Training set too small with(" + size + ")");

                // find best hyperparameters
                var result = optimizer.OptimizeBest(probe);
                var best = result.ParameterSet;
                var error = result.Error;

                return result;
            }
            catch (Exception e)
            {
                if (e.Message.Contains("Sequence contains no elements"))
                    throw new Exception("Data insufficient for machine learning");
                else
                    Log.error("TRAINER", "Exception: (" + e.Message + ")", e);


                
            }
         
            return null;
        }

        protected OptimizerResult evaluateClassificationError(T pMLModel, double[] p)
        {
            var testPredictions = pMLModel.Predict(testSet.Observations);

            var matrix = ConfusionMatrix.from(testSet, testPredictions, (this.mlmodel as MLClassificationModel).CLASSES);

            /*
            var errorMetric = new TotalErrorClassificationMetric<double>();
            this.testError = errorMetric.Error(testSet.Targets, testPredictions);

            Log.info("ML", "Internal error set to (" + this.testError + ")");
            */
             

            Log.info("ML", "Confusion matrix pre-adjustment\n" + matrix.ToString());


            matrix = (this.mlmodel as MLClassificationModel).adjustConfusionMatrix(matrix);
             
            this.testError = 1-matrix.Accuracy;

            this.testDetails = matrix.ToString();
            
            Log.info("ML", "Confusion matrix after adjustment\n" + this.testDetails);           

            this.incProgress();

            if (p == null)
                return null;

            return new OptimizerResult(p, this.testError);
        }
        public void splitSet(double pTrainingShare = 0.7)
        {
            var splitter = new NoShuffleTrainingTestIndexSplitter<double>(trainingPercentage: pTrainingShare);

            this.split = splitter.SplitSet(features, labels);
        }

        abstract public IParameterSpec[] getParameters(int pParmCount);

        protected void evaluateRegressionError(double[] pTestSet, double[] pPredictions)
        {
            var errorMetric = new MeanAbsolutErrorRegressionMetric();

            var msqrError = errorMetric.Error(pTestSet, pPredictions);

            var relativeMetric = new RootMeanSquarePercentageRegressionMetric();

            //var relativeError = reve(pTestSet, pPredictions);
            var relativeError = relativeMetric.Error(pTestSet, pPredictions);

            var coefDet = new CoefficientOfDeterminationMetric();

            var coef = coefDet.Error(pTestSet, pPredictions);

            this.testError = msqrError;

            this.testDetails = "MeanAbsError: ".PadRight(26) + msqrError + "\nRelative MSQR: ".PadRight(26) + relativeError + "\nR2: ".PadRight(26) + coef;
        }

        
        public override double start(double[] p)
        {
            properties = p;
             
            var result = this.probe(p);

            return result != null ? result.Error : this.testError;
        } 
        abstract public OptimizerResult probe(double[] p);
        public override Dictionary<string, double> getFeatureImportance() => model.GetVariableImportance(this.nameToIndex);



    }
}
