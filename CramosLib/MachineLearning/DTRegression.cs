using CommandLine;
using Cramos.Commands;
using ICSharpCode.SharpZipLib.GZip;
using Microsoft.ML.Tokenizers;
using Npgsql.Replication.PgOutput.Messages;
using SharpLearning.Common.Interfaces;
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

namespace Cramos
{

    // https://github.com/mdabros/SharpLearning/wiki/hyperparameter-tuning
    
    public class DTRegression : SharpLearningTrainer<RegressionDecisionTreeModel>
    {

        public DTRegression()
        {
        }

        public DTRegression(IFeatureDataSet pDS) : base(pDS)
        {
        }

        public override IPrediction.Prediction predict(ArraySegment<double> p) => new IPrediction.Prediction { prediction = this.model.Predict(ModelUtils.ToFlatArray(p)), certainty = double.NaN };

        public override OptimizerResult probe(double[] p)
        {
            var learner = new RegressionDecisionTreeLearner();

            if (p != null)
                learner = new RegressionDecisionTreeLearner(seed:(int)p[0]);
       
            model = learner.Learn(trainSet.Observations, trainSet.Targets);

            var testPredictions = model.Predict(testSet.Observations);

            this.evaluateRegressionError(testSet.Targets, testPredictions);

            this.incProgress();

            
            if (p == null)
                return null;

            return new OptimizerResult(p, testError);
        }
 
        public override string explain(double[] pProp) => explainProperties(pProp);

        public static string explainProperties(double[] pProp)
        {
            return "MaxTreeDepth: " + pProp[0] + " Minimum Split Size: " + pProp[1] + " FeaturesSplit: " + pProp[2] + " MinGain: " + pProp[3] + " Seed: " + pProp[4];
        }

        public override IParameterSpec[] getParameters(int pParmCount) => getParametersForRegression(pParmCount);
      
        public static IParameterSpec[] getParametersForRegression(int pParmCount)
        {
            // maximumTreeDepth 2000, minimumsplitsize =1 , featurprsplit=0, minimuminfogain = 0.0000001, seed=42
            var parameters = new IParameterSpec[]
            {
                new MinMaxParameterSpec(min: 100, max: 3000,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // maxtreedepth

                new MinMaxParameterSpec(min: 1, max:  pParmCount,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // minimumsplitsize

                new MinMaxParameterSpec(min: 0, max: 1,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // featuresplit

                new MinMaxParameterSpec(min: 1E-06, max: 1E-05,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Continuous), // minimuminfogain
                
                new MinMaxParameterSpec(min: 10, max: 1000,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), //  seed

            };

            return parameters;
        }
    }
}
