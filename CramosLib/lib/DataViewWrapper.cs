using Bybit.Net.Clients.V5;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers.FastTree;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Threading.Tasks;
using static Cramos.DataViewWrapper;

namespace Cramos
{
    public class DataViewWrapper : IEnumerable<MLDataPoint>
    {

        public class LocalPrediction
        {
            [ColumnName("PredictedLabel")]
            public UInt32 prediction;
            [ColumnName("Score")]
            public float[] scores;
            

            public IPrediction.Prediction normalize()
            {

                if (this.scores != null && this.prediction != 0 && this.scores.Length > 0 && this.scores.Contains(float.NaN) == false && this.prediction <= this.scores.Length)
                    return new IPrediction.Prediction() { prediction = this.prediction - 1, certainty = this.scores[this.prediction - 1] };


                Log.console("ERROR>> PRED " + this.prediction + " scores len " + (this.scores?.Length ?? 0) + " " + (this.scores != null ? string.Join(",", this.scores) : ""));

                return new IPrediction.Prediction() { prediction = double.NaN, certainty = double.NaN };
            }
        };
        
        public class MLDataPoint
        {
       //     [KeyType()]
            public UInt32 Label;
            [VectorType()]
            public double[] features;
            public float prediction;
            public float certainty;

            public void from(double[] p)
            {
                for (int i = 0; i < p.Length; i++)
                {
                    features[i] =  p[i];
                }
            }
        };
        
        private MLDataSet set;
        private long _index;

        public DataViewWrapper(MLDataSet pDS) {
            this.set = pDS;
            this._index = -1;

        }


        public IEnumerator<MLDataPoint> GetEnumerator()
        {
            this._index = -1;
            while (++_index < this.set.Count)
            {
                var dp = this.set[_index];


                var v = new MLDataPoint() {/* fxtodo Label = (UInt32)dp.label,*/ features = dp.features.Select(x => x).ToArray() };
                    
           //    Log.console("Returning v label " + v.Label + " with features ("+string.Join(',', v.Features)+")");

                yield return v;
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
