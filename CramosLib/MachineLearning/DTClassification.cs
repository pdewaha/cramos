using CommandLine;
using Cramos.Commands;
using DapperExtensions.Predicate;
using ICSharpCode.SharpZipLib.GZip;
using Microsoft.ML.Tokenizers;
using Npgsql.Replication.PgOutput.Messages;
using SharpLearning.Common.Interfaces;
using SharpLearning.Containers.Matrices;
using SharpLearning.CrossValidation.TrainingTestSplitters;
using SharpLearning.DecisionTrees.ImpurityCalculators;
using SharpLearning.DecisionTrees.Learners;
using SharpLearning.DecisionTrees.Models;
using SharpLearning.DecisionTrees.TreeBuilders;
using SharpLearning.GradientBoost.Learners;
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
    
    public class DTClassification : SharpLearningTrainer<ClassificationDecisionTreeModel>
    {
        public DTClassification()
        {
            
        }

        public DTClassification(IFeatureDataSet pDS) : base(pDS)
        {
        }



        public override OptimizerResult probe(double[] p)
        {
            var learner = new ClassificationDecisionTreeLearner();
                        
            if (p != null)
                learner = new ClassificationDecisionTreeLearner(seed: (int)p[0]);
             
            this.model = learner.Learn(trainSet.Observations, trainSet.Targets);

            return this.evaluateClassificationError(model,  p);                                
        }


        public override string explain(double[] pProp) => DTRegression.explainProperties(pProp);
               

        public override IParameterSpec[] getParameters(int pParmCount) => DTRegression.getParametersForRegression(pParmCount);


        public override IPrediction.Prediction predict(ArraySegment<double> p)
        {
            var tmp = this.model.PredictProbability(ModelUtils.ToFlatArray(p));

            return new IPrediction.Prediction() { prediction = tmp.Prediction, certainty = tmp.Probabilities[tmp.Prediction] };
        }
      
    }
}
