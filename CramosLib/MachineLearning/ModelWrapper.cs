using SharpLearning.Common.Interfaces;
using SharpLearning.Containers.Matrices;
using SharpLearning.Containers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SharpLearning.DecisionTrees.Models;
using SharpLearning.RandomForest.Models;
using static TorchSharp.torch.utils;
using SharpLearning.DecisionTrees.Nodes;
using Microsoft.ML;
using static Cramos.IPrediction;
using System.IO;
using Tensorflow.Keras.Engine;

namespace Cramos 
{
    public interface IPrediction
    {

        public struct Prediction
        {
            public double prediction;
            public double certainty;
        };

        public bool isClassifer { get; }    

        public Prediction score(ArraySegment<double> pInput);

        public Type getModelType();
    }

    public class ModelWrapper : IPrediction
    {

        public bool isClassifer => typeof(ClassificationForestModel) == this.predictor.GetType() || typeof(ClassificationDecisionTreeModel) == this.predictor.GetType() || typeof(PredictionEngine<DataViewWrapper.MLDataPoint, DataViewWrapper.LocalPrediction>) == this.predictor.GetType();

        public class SaveStruct
        {
            public int type;
            public ClassificationDecisionTreeModel[] trees;
            public double[] features;
            public BinaryTree binTree;
            public RegressionDecisionTreeModel[] regTrees;


            public byte[] mlNetTransformer;
            
        }

        private Object predictor;
        private Dictionary<double, double> constant;

        public ModelWrapper(Object pInner)
        {
            this.predictor = pInner;          
        }

        public Type getModelType() => this.predictor.GetType();

        IPrediction.Prediction IPrediction.score(ArraySegment<double> pInput)
        {

            if (typeof(ClassificationForestModel) == getModelType())
            {
                var tmp = (this.predictor as ClassificationForestModel).PredictProbability(ModelUtils.ToFlatArray(pInput));

                return new IPrediction.Prediction() { prediction = tmp.Prediction, certainty = tmp.Probabilities[tmp.Prediction] };
            }

            if (typeof(ClassificationDecisionTreeModel) == getModelType())
            {
                var tmp = (this.predictor as ClassificationDecisionTreeModel).PredictProbability(ModelUtils.ToFlatArray(pInput));

                return new IPrediction.Prediction() { prediction = tmp.Prediction, certainty = tmp.Probabilities[tmp.Prediction] };
            }

            if (typeof(RegressionForestModel) == getModelType())
            {
                var tmp =  (this.predictor as RegressionForestModel).PredictCertainty(ModelUtils.ToFlatArray(pInput));

                return new IPrediction.Prediction() { prediction = tmp.Prediction, certainty = tmp.Variance };
            }

            if (typeof(RegressionDecisionTreeModel) == getModelType())
            {
                return new IPrediction.Prediction() { prediction = (this.predictor as RegressionDecisionTreeModel).Predict(ModelUtils.ToFlatArray(pInput)), certainty = double.NaN };
            }

            if (typeof(PredictionEngine<DataViewWrapper.MLDataPoint, DataViewWrapper.LocalPrediction>) == getModelType())
            {
                var input = new DataViewWrapper.MLDataPoint() { features = pInput.Select(x => x).ToArray() };
                var prediction = (this.predictor as PredictionEngine<DataViewWrapper.MLDataPoint, DataViewWrapper.LocalPrediction>).Predict(input);


                return prediction.normalize();
            }


            return new IPrediction.Prediction() {  prediction= double.NaN , certainty= double.NaN };  
        }


        public static IPrediction from(SaveStruct pData)
        {

            if (pData.type==1)
                return new ModelWrapper(new ClassificationForestModel(pData.trees, pData.features));

            if(pData.type == 2)
                return new ModelWrapper(new ClassificationDecisionTreeModel(pData.binTree));

            if (pData.type == 3)
                return new ModelWrapper(new RegressionForestModel(pData.regTrees, pData.features));

            if (pData.type == 4)
                return new ModelWrapper(new RegressionDecisionTreeModel(pData.binTree));

            if (pData.type == 5)
            {                

                using (var memoryStream = new MemoryStream(pData.mlNetTransformer))
                {
                    var mlc = new MLContext();
                    DataViewSchema inputSchema;
                    ITransformer loadedModel = mlc.Model.Load(memoryStream, out inputSchema);
                    
                    return new ModelWrapper(mlc.Model.CreatePredictionEngine<DataViewWrapper.MLDataPoint, DataViewWrapper.LocalPrediction>(loadedModel, inputSchema));
                }
            }


            return null;
        }

        public static SaveStruct save(long pID, Object pPayload)
        {

            if (pPayload.GetType() == typeof(ClassificationForestModel))
                return new SaveStruct() { type=1, trees = (pPayload as ClassificationForestModel).Trees, features = (pPayload as ClassificationForestModel).GetRawVariableImportance() };

            if (pPayload.GetType() == typeof(ClassificationDecisionTreeModel))
                return new SaveStruct() { type=2, binTree = (pPayload as ClassificationDecisionTreeModel).Tree };

            if (pPayload.GetType() == typeof(RegressionForestModel))
                return new SaveStruct() { type=3, regTrees = (pPayload as RegressionForestModel).Trees, features = (pPayload as RegressionForestModel).GetRawVariableImportance() };

            if (pPayload.GetType() == typeof(RegressionDecisionTreeModel))
                return new SaveStruct() { type=4,binTree = (pPayload as RegressionDecisionTreeModel).Tree };

            if (pPayload.GetType() == typeof(SaveStruct))
                return pPayload as SaveStruct;

            throw new Exception("Unkown type in ML in ModelWrapper class ("+pPayload.GetType()+")");
        }

    }
}
