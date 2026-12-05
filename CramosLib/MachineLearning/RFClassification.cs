using CommandLine;
using Cramos.Commands;
using ICSharpCode.SharpZipLib.GZip;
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

    public class RFClassification : SharpLearningTrainer<ClassificationForestModel>
    {
     
        public RFClassification()
        {

        }
        
        public RFClassification(IFeatureDataSet pDS) : base(pDS)
        {
        }

        public override IPrediction.Prediction predict(ArraySegment<double> p) {
             
            var tmp = this.model.PredictProbability(ModelUtils.ToFlatArray(p));

            return new IPrediction.Prediction { prediction = tmp.Prediction, certainty = tmp.Probabilities[tmp.Prediction] };
        }

        public override OptimizerResult probe(double[] p)
        {
            var learner = new ClassificationRandomForestLearner();

            if (p != null)
                learner = new ClassificationRandomForestLearner(trees:(int)p[0],minimumSplitSize:(int)p[1], maximumTreeDepth:(int)p[2], 0/* (int)p[3]*/, subSampleRatio: (double)p[4]);

            this.model = learner.Learn(trainSet.Observations, trainSet.Targets);

            return this.evaluateClassificationError(model, p);
        }

        public override string explain(double[] pProp) => RFRegression.explainProperites(pProp);
        
  
        public override IParameterSpec[] getParameters(int pParmCount) => RFRegression.getParametersForRegression(pParmCount);
    }
}
