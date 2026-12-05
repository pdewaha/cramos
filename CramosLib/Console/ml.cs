using CsvHelper;
using CsvHelper.Expressions;
using DapperExtensions;
using MathNet.Numerics;
using MathNet.Numerics.Financial;
using MathNet.Numerics.Statistics;
using MemoryPack;
using MemoryPack.Compression;
using Microsoft.ML.Data;
using Microsoft.ML;
using Microsoft.ML.Tokenizers;
using Microsoft.ML.TorchSharp.AutoFormerV2;
using Microsoft.ML.Trainers;
using Microsoft.ML.Transforms.TimeSeries;
using Newtonsoft.Json;
using SharpLearning.Containers.Matrices;
using SharpLearning.CrossValidation.TrainingTestSplitters;
using SharpLearning.Metrics.Regression;
using SharpLearning.Optimization;
using SharpLearning.RandomForest.Learners;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;
using Tensorflow.Keras.Engine;
using static Cramos.Cramos;
using System.Reflection;
using CryptoExchange.Net.CommonObjects;

namespace Cramos.Commands
{
    public class ml : Command
    {
        public const bool ONLY_RANDOM = false;

        private F64Matrix obs;
        private double[] labels, data;
        private string[] names = new string[] { "hint", "random" };
        private void init()
        {
            data = zigzag((int)(16001 / 84d), 84, 1, 10, 0).ToArray();
            obs = new F64Matrix(data.Length, 2);        
            labels = new double[obs.RowCount];
        }

        void initRegression(int pDist)
        {
            this.init();

            for (var i = 0; i < data.Length-pDist; i++)
                labels[i] = data[i] - data[i + pDist];

            var r = new Random();
            for (var i = 0; i < data.Length; i++)
            {
                if (i < data.Length)
                {
                    if (i == 0 || i >= obs.RowCount)
                        obs[i, 0] = 0;
                    else
                    if (data[i] > data[i - 1])
                        obs[i, 0] = 1;
                    else
                    if (data[i] < data[i - 1])
                        obs[i, 0] = -1;


                    if (ONLY_RANDOM)
                        obs[i, 0] = r.Next();

                    obs[i, 1] = r.Next();
                }
            }
        }

        void initClassification(int pDist)
        {
            this.init();

            for (var i = 0; i < data.Length- pDist; i++)
                labels[i] = (data[i] - data[i + pDist]) > 0 ? 2 : 1;

            var r = new Random();
            for (var i = 0; i < data.Length; i++)
            {
                if (i < data.Length)
                {
                    if (i == 0 || i >= obs.RowCount)
                        obs[i, 0] = 0;
                    else
                    if (data[i] > data[i - 1])
                        obs[i, 0] = 1;
                    else
                    if (data[i] < data[i - 1])
                        obs[i, 0] = -1;

                    if (ONLY_RANDOM)
                        obs[i, 0] = r.Next();
                    obs[i, 1] = r.Next();
                }
            }
        }
        async public Task<bool> all(string distance = "1")
        {

            Log.console("\n\nRandom Forest Classifier");
            await this.rfc(distance);

            Log.console("\n\nDecision Tree Classifier");
            await this.dtc(distance);

            Log.console("\n\nRandom Forest Regression");
            await this.rfr(distance);

            Log.console("\n\nDecision Tree Regression");
            await this.dtr(distance);

            return true;
        }

        private static IEnumerable<DataViewWrapper.MLDataPoint> GenerateRandomDataPoints(int count,
          int seed = 0)

        {/*
            var random = new Random(seed);
            float randomFloat() => (float)(random.NextDouble() - 0.5);
            for (int i = 0; i < count; i++)
            {
                // Generate Labels that are integers 1, 2 or 3
                var label = random.Next(1, 4);
                yield return new DataViewWrapper.MLDataPoint
                {
                    Label = (uint)label,
                    // Create random features that are correlated with the label.
                    // The feature values are slightly increased by adding a
                    // constant multiple of label.
                    features = Enumerable.Repeat(label, 9)
                        .Select(x => randomFloat() + label * 0.2f).ToArray()

                };
            }*/

            return null;
        }
        async public Task<bool> load()
        {

            var p = new CandlePostProcessor(new Fabric.Pad());
            p.Process();

            return true;
        }

        public void bb()
        {
             
        }
        async public Task<bool> test()
        {
            var schemaDef = SchemaDefinition.Create(typeof(DataViewWrapper.MLDataPoint));

            schemaDef[nameof(DataViewWrapper.MLDataPoint.features)].ColumnType = new VectorDataViewType(NumberDataViewType.Single, 9);

            var mlc = new MLContext();

            var data = mlc.Data.LoadFromEnumerable(GenerateRandomDataPoints(500, seed: 123), schemaDef);
            //var preview = data.Preview(maxRows: 100);

            var schema = data.Schema;

            var pipeline = mlc.Transforms.Conversion.MapValueToKey(nameof(DataViewWrapper.MLDataPoint.Label))
            .Append(mlc.Transforms.Concatenate("Features", "Features"))
            //.Append(mlc.Transforms.Conversion.MapKeyToValue("PredictedLabel"))
         //   .Append(mlc.Transforms.Conversion.MapKeyToValue("PredictedLabel"))
            .Append(mlc.MulticlassClassification.Trainers.SdcaMaximumEntropy());

            var model = pipeline.Fit(data);
            
            mlc.Model.Save(model, data.Schema, "/tmp/model.zip");

            // Load model.
            using (var file = File.OpenRead("/tmp/model.zip"))
            {
                var mm = (ITransformer)mlc.Model.Load(file, out schema);

                var predictor = mlc.Model.CreatePredictionEngine<DataViewWrapper.MLDataPoint, DataViewWrapper.LocalPrediction>(mm, schema);

                //var tmp = new DataViewWrapper.MLDataPoint() { features = new float[9] { 0.1f, 0.2f, 0f, 0f, 0f, 0f, 0f, 0f, 0f } };
                //var r = predictor.Predict(tmp);

                //Log.console("PREDICTION " + r.scores);
            }

            var predictions = model.Transform(data);
            var metrics = mlc.MulticlassClassification.Evaluate(predictions, "Label", "Score");

            var confusionMatrix = metrics.ConfusionMatrix;
            var classNames = confusionMatrix.PerClassPrecision.Count;
            /*
            if (this.mlDataSet.classes != null)
            {
                var cfm = new ConfusionMatrix(this.mlDataSet.classes);

                for (int i = 0; i < classNames; i++)
                    for (int j = 0; j < classNames; j++)
                        cfm.IncrementValue(i, j, (int)confusionMatrix.Counts[i][j]);


                Log.info("MCLR", "My confusion matrix accuracy: " + cfm.Accuracy);
                Log.info("MCLR", cfm.ToString(null));
            }
            */
            Log.info("MCLR", $"Macro Accuracy: {metrics.MacroAccuracy}");
            Log.info("MCLR", $"Micro Accuracy: {metrics.MicroAccuracy}");
            Log.info("MCLR", $"Log Loss: {metrics.LogLoss}");


            Log.info("MCLR", metrics.ConfusionMatrix.GetFormattedConfusionTable());

            return true;
        }

        async public Task<bool> dtr(string distance = "1")
        { 
            this.initRegression(Utils.isNumeric(distance) ? Int32.Parse(distance) : 1);
             /*
            var trainer = new DTRegression(obs, labels, names);
            trainer.prepare(null);
            var result = trainer.start(null);

            trainer.dump(); 
             */
            return true;
        }





        async public Task<bool> rfr(string distance = "1")
        {
            this.initRegression(Utils.isNumeric(distance) ? Int32.Parse(distance) : 1);
            /*
            var trainer = new RFRegression(obs, labels, names);
            trainer.prepare(null);
            var result = trainer.start(null);

            trainer.dump();
            */
            return true;
        }


        async public Task<bool> dtc(string distance="1")
        {
            this.initClassification(Utils.isNumeric(distance) ? Int32.Parse(distance) : 1);
            /*
            var trainer = new DTClassification(obs, labels, names);
            trainer.prepare(null);
            var result = trainer.start(null);

            trainer.dump();
            */
            return true;
        }





        async public Task<bool> rfc(string distance = "1")
        {
            this.initClassification(Utils.isNumeric(distance) ? Int32.Parse(distance) : 1);
            /*
            var trainer = new RFClassification(obs, labels, names);
            trainer.prepare(null);
            var result = trainer.start(null);

            trainer.dump();
            */
            return true;
        }


        public static List<double> zigzag(int pPeriods, int pItemPerPeriod, double pBottom, double pTop, int pIntervalInMs)
        {
            List<double> set = new List<double>();

            var delta = ((double)pTop - pBottom) / ((double)pItemPerPeriod / 2d);

            for (var i = 0; i < pPeriods; i++)
            {
                set.AddRange(linear(pItemPerPeriod / 2, pBottom, pTop, pIntervalInMs));
                set.AddRange(linear(pItemPerPeriod / 2, pTop, pBottom, pIntervalInMs));
            }

            return set;
        }

        public static List<double> linear(int pItems, double pFirstPrice, double pLastPrice, int pIntervalInMs)
        {
            var set = new List<double>();

            var delta = ((double)pLastPrice - pFirstPrice) / (double)pItems;
            for (var j = 0; j < pItems; j++)
                set.Add((pFirstPrice + (j * delta)));

            return set;
        }

    }
}