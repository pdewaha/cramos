using CsvHelper.Configuration.Attributes;
using MathNet.Numerics.Statistics;
using MemoryPack;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using static Cramos.Candles;

namespace Cramos
{
    public class Bar
    {

        public struct Metric
        {
            public long Count;
            public double Minimum;
            public double Maximum;
            public double Mean;
            public double Variance;
            public double StandardDeviation;
            public double Skewness;
            public double Kurtosis;
            public double last;

            public string ToString() => " Count [" + this.Count + "] Mean ["+this.Mean.R()+"] Dev ["+this.StandardDeviation.R()+"]";

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Reset()
            {
                Count = 0;
                Mean = double.NaN;
                Variance = double.NaN;
                StandardDeviation = double.NaN;
                Skewness = double.NaN; 
                Kurtosis = double.NaN; 
                Maximum = double.NaN;
                Minimum = double.NaN;
                last = double.NaN;
            }
        }

        public double Trades;

        public double Open;
        public double Close;
        public double High;
        public double Low;
        public double duration;

        public long startTS;
        public long stopTS;

        [MemoryPackIgnore, JsonIgnore, Ignore]
        public DateTimeOffset startDate => this.startTS.FromNanos();

        [MemoryPackIgnore, JsonIgnore, Ignore]
        public DateTimeOffset stopDate => this.stopTS.FromNanos();

        public Bar.Metric[] metrics;
       /*
        public void Reset(long pStartTS, double pPrice)
        {
            this.Open = pPrice;
            this.Low = pPrice;
            this.High = pPrice;
            this.startTS = pStartTS;
        }
    */

        //public RunningMetric this[MicroMetric.ID i] => this.metrics.Get((int)i);

        public Bar()
        {
            this.metrics = new Bar.Metric[Settings.PREALLOCATED_MICROMETRICS];

          
            this.Reset(0, 0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Reset(long pTS, double pPrice)
        {
            this.startTS = pTS;
            this.stopTS = 0;
            this.Open = pPrice;
            this.High = pPrice;
            this.Low = pPrice;
            this.Close = pPrice;
            this.duration = 0;
            this.Trades = 0;

       
            for (int i = 0; i < metrics.Length; i++)
            {
                metrics[i].Reset();
            }
            
        }
        public ref Metric get(MicroMetric.ID pID) => ref this.metrics[(int)pID];

        public bool isValid()
        {
            if (High < Low || Open > High || Close > High || Open < Low || Close < Low)
                return false;

            return true;
        }

        public bool containsNulls()
        {
            return (Close == 0 || High == 0 || Close == 0 || Open == 0);
        }

        public override string ToString()
        {
            return "Start [" + this.startDate + "] stop [" + this.stopDate + "] O [" + this.Open.R(4) + "] H [" + this.High.R(4) + "] L [" + this.Low.R(4) + "] C [" + this.Close.R() + "], with volume (" + this.duration + ") and trades ("+this.Trades+")";
        }
         

    }
}
