using Microsoft.CodeAnalysis;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Tokenizers;
using SharpLearning.Containers.Matrices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Keras.Engine;
using static Cramos.DataViewWrapper;

namespace Cramos 
{

    public class MLDataSet: IFeatureDataSet
    {

        public enum SPLIT { SHUFFLE, SERIES };

        protected IFeatureDataSet ds;


        protected string[] names;
        protected string[] classes;
       // protected ScalableStructure<DataPoint> data => ds.data;

        public MLDataSet(IFeatureDataSet pDS, string[] pNames, string[] pClasses) 
        {
            this.ds = pDS;
            this.names = pNames;
            this.classes = pClasses;
        }

        public int featureSize => names.Length;
        public int classSize => names!=null ? names.Length : 0;
        public string[] getClasses() => this.classes;
        public string[] getFeatureNames() => this.names;

        public virtual long Count => this.ds.Count;
        public virtual ref DataPoint this[long i] => ref this.ds[i];

        public IEnumerable<MLDataPoint> getEnumerator() => new DataViewWrapper(this);


        public (MLDataSet training, MLDataSet testing) split(double pTrainingSizeRatio, SPLIT pSplit)
        {
            if ( pSplit== SPLIT.SHUFFLE ) 
                return (new MLSubDataSetShuffled(this, this.names, this.classes, pTrainingSizeRatio, false), new MLSubDataSetShuffled(this, this.names, this.classes, pTrainingSizeRatio, true));

            return (new MLSubDataSetSeries(this, this.names, this.classes, pTrainingSizeRatio, false), new MLSubDataSetSeries(this, this.names, this.classes, pTrainingSizeRatio, true));
        }

        public (F64Matrix observations, double[] labels) toSharpLearning(bool pTrainingData)
        {       
            var labels = new double[this.Count];
            var matrix = new F64Matrix((int)this.Count, this.names.Length);

            for (int i = 0; i < this.Count; i++)
            {
                ref DataPoint dp = ref this[i];
             
                for (int j = 0; j < this.names.Length; j++)
                    matrix[i, j] = dp.features[j];

                labels[i] = dp.label.label;

                dp.trainingdata = (byte) (pTrainingData ? 1 : 0);
            }

            return (matrix, labels);
        }


        public IDataView toMLNET()
        {
            var schemaDef = SchemaDefinition.Create(typeof(DataViewWrapper.MLDataPoint));

            schemaDef[nameof(DataViewWrapper.MLDataPoint.features)].ColumnType = new VectorDataViewType(NumberDataViewType.Single, this.featureSize);
            schemaDef[nameof(DataViewWrapper.MLDataPoint.Label)].ColumnType = new KeyDataViewType(typeof(UInt32), this.classSize);

            return new MLContext().Data.LoadFromEnumerable<DataViewWrapper.MLDataPoint>(this.getEnumerator(), schemaDef);
        }

        public void setLabelContext(int i)
        {
            throw new NotImplementedException();
        }
        /*

[MethodImpl(MethodImplOptions.AggressiveInlining)]
private bool qualifyDataPoint(ref DataPoint pDP) => TEMPORAL_SPLIT ? true : (pDP.trainingdata == 0 && rnd.NextDouble() <= this.trainingSizePercentage);

/*
public (F64Matrix observations, double[] labels) splitForSharpLearning()
{
   this.trainingSizePercentage = Settings.CRAMOS_TRAINING_PERCENTAGE;

   var size = (int) Math.Round(this.ds.Size * this.trainingSizePercentage);
   var labels = new double[size];
   var matrix = new F64Matrix(size, this.ds.names.Length);

   int k = 0;
   while (k < size)
   {
       for (int i = 0; i < this.ds.data.Count; i++)
       {
           ref DataPoint dp = ref this.ds.data.get(i);

           if (this.qualifyDataPoint(ref dp)==false)
               continue;

           for (int j = 0; j < this.ds.names.Length; j++)
               matrix[k, j] = dp.Features[j];

           labels[k] = dp.label;

           dp.trainingdata = 1;

           k++;
           if (k == size)
               break;
       }
   }

   return (matrix, labels);
}

[MethodImpl(MethodImplOptions.AggressiveInlining)]
private bool qualifyDataPoint(ref DataPoint pDP) => TEMPORAL_SPLIT ? true : (pDP.trainingdata == 0 &&  rnd.NextDouble() <= this.trainingSizePercentage);*/

    }
}
