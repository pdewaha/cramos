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
     
    public class MLNETMultiClassLogisticRegression : MLNetClassificationTrainer
    {

        public MLNETMultiClassLogisticRegression() : base()
        {
        }
        
        public MLNETMultiClassLogisticRegression(IFeatureDataSet pDS) : base(pDS)
        {
        }


        public override ITransformer getTransformer(IDataView pData)
        {
            var pipeline = this.mlc.Transforms.Conversion.MapValueToKey(nameof(DataViewWrapper.MLDataPoint.Label))
            .Append(mlc.Transforms.Concatenate("Features", "Features"))
            .Append(mlc.MulticlassClassification.Trainers.SdcaMaximumEntropy());

            return pipeline.Fit(pData);
        }

    }
}
