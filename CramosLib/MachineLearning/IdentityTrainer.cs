using CommandLine;
using Cramos.Commands;
using ICSharpCode.SharpZipLib.GZip;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.ML.Tokenizers;
using Npgsql.Replication.PgOutput.Messages;
using SharpLearning.Common.Interfaces;
using SharpLearning.Containers.Matrices;
using SharpLearning.CrossValidation.TrainingTestSplitters;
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
using static Cramos.ML;

namespace Cramos
{ /*
    public class IdentityTrainer : Trainer
    { 
        public override double error => 0;

        public IdentityTrainer()
        {

        }

        public IdentityTrainer(FeatureSet pFeatures, LabelSet pLabels, Func<Label, double> pTargeter) : base(pFeatures, pLabels, pTargeter)
        {
        }

        public override OptimizerResult scan(IParameterSpec[] pP, int pIterations, Action<double, double> pProgress)
        {

            var backSplit = this.split;

            try
            {
                var splitter = new NoShuffleTrainingTestIndexSplitter<double>(trainingPercentage: 0.25);

                this.split = splitter.SplitSet(this.split.TrainingSet.Observations, this.split.TrainingSet.Targets);

                var optimizer = new RandomSearchOptimizer(pP, iterations: pIterations, runParallel: true);

                this.progressCallback = pProgress;                 

                // find best hyperparameters
                var result = optimizer.OptimizeBest(probe);
                var best = result.ParameterSet;
                var error = result.Error;

                return result;
            }
            catch (Exception e)
            {
                Log.error("TRAINER", "Exception: (" + e.Message + ")", e);
            }
            finally
            {
                this.split = backSplit;
            }


            return null;
        }

        public override void prepare(double pSplitRatio = 0.7)
        {
            this.splitSet(pSplitRatio);
        }

        public override double start(double[] p)
        {
            var result = this.probe(p);
            this.testError = result.Error;
            return result.Error;
        }

      
        public override double predict(double[] f) => f[0];

        public OptimizerResult probe(double[] p)
        {
            var learner = new binaryclass();

            if (p != null)
                learner = new ClassificationRandomForestLearner((int)p[0], (int)p[1], (int)p[2], (int)p[3], subSampleRatio: (double)p[4]);

            model = learner.Learn(trainSet.Observations, trainSet.Targets);

            var testPredictions = model.Predict(testSet.Observations);
            var metric = new TotalErrorClassificationMetric<double>();

            //var translation = new Dictionary<double, string> { { 0, "Short" }, { 1, "Crab" }, { 2, "Long" } };

            Log.debug("CLASSTRAINER", metric.ErrorString(testSet.Targets, testPredictions));

            iterations++;

            var error = metric.Error(testSet.Targets, testPredictions);

            this.progressCallback((double) iterations / (double)totalIterations, error);

            return new OptimizerResult(p, error);
        }


        public override Dictionary<string, double> getFeatureImportance() => new Dictionary<string, double> ();

        public override void dump()
        {

            base.dump();

      
        }


        public override bool save(ModelPackage pPackage)
        {
            return true;
        }

        public override bool load(ModelPackage pPackage)
        {
            return true;
        }

    }*/
}
