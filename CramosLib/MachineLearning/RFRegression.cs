using CommandLine;
using Cramos.Commands;
using ICSharpCode.SharpZipLib.GZip;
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
{

    // https://github.com/mdabros/SharpLearning/wiki/hyperparameter-tuning

    public class RFRegression : SharpLearningTrainer<RegressionForestModel>
    {
     
        public RFRegression()
        {

        }
        
        public RFRegression(IFeatureDataSet pDS) : base(pDS)
        {
        }

        public override IPrediction.Prediction predict(ArraySegment<double> p)
        {
            var tmp = this.model.PredictCertainty(ModelUtils.ToFlatArray(p));

            return new IPrediction.Prediction { prediction = tmp.Prediction, certainty = tmp.Variance };
        }

         
        public override OptimizerResult probe(double[] p)
        {
            var learner = new RegressionRandomForestLearner();
 
            if (p != null)
                learner = new RegressionRandomForestLearner((int)p[0], (int)p[1], (int)p[2], (int)p[3], subSampleRatio: (double)p[4]);

          //  Log.console(System.Environment.CurrentManagedThreadId + " Launching probe on obj "+this.GetHashCode());
            model = learner.Learn(trainSet.Observations, trainSet.Targets);
           // Log.console(System.Environment.CurrentManagedThreadId + " Learn done " + this.GetHashCode());
            var testPredictions = model.Predict(testSet.Observations);

            this.evaluateRegressionError(testSet.Targets, testPredictions);
            //Log.console(System.Environment.CurrentManagedThreadId + " Finished probe " + this.GetHashCode()+" Result "+testError);
            this.incProgress();

            if (p == null)
                return null;

            return new OptimizerResult(p, testError);
        }
    
        public override IParameterSpec[] getParameters(int pParmCount) => getParametersForRegression(pParmCount);

        public override string explain(double[] pProp) => explainProperites(pProp);

        public static string explainProperites(double[] pProp)
        {
            return "Trees: " + pProp[0] + " Node Split Size: " + pProp[1] + " MaxTreeDepth" + pProp[2] + " FeaturesSplit" + pProp[3] + " SubSampleRatio " + pProp[4];
        }

        public static IParameterSpec[] getParametersForRegression(int pParmCount)
        {
            // minimumSplitSize, maxTreeDepth, featureSplit, subSampleRatio
            var parameters = new IParameterSpec[]
            {
                new MinMaxParameterSpec(min: 2, max: 10,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // trees

                new MinMaxParameterSpec(min: 2, max: 10,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // node split size

                new MinMaxParameterSpec(min: 100, max: 2500,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // maximumTreeDepth

                new MinMaxParameterSpec(min: 0, max: pParmCount,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // featuresPrSplit

                new MinMaxParameterSpec(min: 0.75, max: 1,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Continuous), // subSampleRatio

            };

            return parameters;
        }
    }
}
