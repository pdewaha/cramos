using CryptoExchange.Net;
using MathNet.Numerics;
using MathNet.Numerics.Statistics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;
using TorchSharp.Modules;
using static Cramos.Asset;

namespace Cramos 
{
    public class TA : FeatureContainer
    {

        protected MicroMetric.ID mm;
        protected Instrument.LENSE? lense;
        protected int? len;

        private Func<Bar.Metric, double>? measureSelector;
        private Func<IEnumerable<double>, IEnumerable<double>> postProcessor;

        private ulong? lastID;

        [Feature]
        public double sum { get; set; }
        [Feature]
        public double last { get; set; }
        [Feature]
        public double dev { get; set; }
        [Feature]
        public double count { get; set; }
        [Feature]
        public double mean { get; set; }
        [Feature]
        public double max { get; set; }
        [Feature]
        public double min { get; set; }
        [Feature]
        public double variance { get; set; }
        [Feature]
        public double wma { get; set; }
        [Feature]
        public double kurtosis { get; set; }
        [Feature]
        public double skewness { get; set; }
        [Feature]
        public double zscore { get; set; }
         
        public TA(MicroMetric.ID pMM, Instrument.LENSE res, int? pCount_Or_Ms = null,  Func<IEnumerable<double>, IEnumerable<double>> pPostProcessor = null, Func<Bar.Metric, double>? pSelector = null) : base()
        {
            mm = pMM;
            this.lense = res;
            len = pCount_Or_Ms;
            postProcessor = pPostProcessor;

            if (res != Instrument.LENSE.FLOW)
                measureSelector = pSelector == null ? static x => x.last : pSelector;
        }

         

         [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected virtual IEnumerable<double> postProcess(IEnumerable<double> pSeries)
        {
            if (postProcessor != null)
                return postProcessor(pSeries);

            return pSeries;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        sealed public override void receiveFeed(Asset pAsset, Instrument pI, EXU pUpdate)
        {
          //  asset = pAsset;

          
            //Log.console("Received " + pUpdate.getFeedType()+" "+pUpdate.getArrivalTime().ms()+" seq "+pUpdate.id);

            if (lense.HasValue && lense.Value!= Instrument.LENSE.FLOW)
                calculateRunningMetric(pAsset, pI, pUpdate);
            else
                calculateMicroMetric(pAsset, pI, pUpdate);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void calculateMicroMetric(Asset pAsset, Instrument pI, EXU pUpdate)
        {
       
            var micrometric = pI.metrics.get(mm);

            if (Settings.ENABLE_TA_CACHE)
            {
                if (lastID.HasValue && micrometric.lastID.HasValue && micrometric.lastID.Value <= lastID.Value)
                {
#if !RELEASE
                    Log.debug("TA", "TA for (" + mm.GetType().Name + ") is up 2 date");
#endif
                    return;
                }
            }

            lastID = micrometric.lastID;

            if (len.HasValue)
            {
                var series = pI.metricIt(mm, len.Value);

                series = postProcess(series);

                var statistics = new DescStats(series);

                materialize(series.FirstOrDefault(double.NaN), statistics);

            }
            else
                materialize(micrometric.Last.val, micrometric.stat100);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void calculateRunningMetric(Asset pAsset, Instrument pI, EXU pUpdate)
        {

            return;
            var measure = pI.candlesIt(lense.Value).Select(x => x.get(mm)).First();

            if (Settings.ENABLE_TA_CACHE)
            {
                /*
                Log.console("CACHE TEST: last " + (lastID ?? 0) + " vs measure last (" + (measure.lastID ?? 0) + ")");

                if (lastID.HasValue && measure.lastID.HasValue && measure.lastID.Value <= lastID.Value)
                {
#if !RELEASE
                    Log.debug("TA", "TA for (" + measure.GetType().Name + ") is up 2 date on candle TA");
#endif
                    return;
                }*/
            }


            //lastID = measure.lastID;

            if (len.HasValue)
            {
                var series = pI.candlesIt(lense.Value).Select(x => measureSelector(x.get(mm))).Take(len.Value);

                // time = pAsset.features.candles(this.res.Value).Take(this.len.Value);

                // is 0 first?
                series = postProcess(series);

                var statistics = new DescStats(series);

                //  Log.console("Stats: mean " + statistics.Mean + " dev " + statistics.StandardDeviation + " wma " + statistics.Count + " date " + pAsset.features.candles(this.res.Value).First().datetime.ms());

                if (double.IsNaN(statistics.Mean))
                {
                    var halt = true;
                }

                materialize(series.FirstOrDefault(double.NaN), statistics);
            }
            else
            {
                materialize(measure);
            }
        }

        private void materialize(double pLast, MoveStats pStats)
        {
            last = pLast;
            dev = pStats.StandardDeviation;
            count = pStats.Count;
            mean = pStats.Mean;
            max = pStats.Maximum;
            min = pStats.Minimum;
            variance = pStats.Variance;
            wma = double.NaN;
            kurtosis = double.NaN;
            skewness = double.NaN;
            sum = pStats.Sum;
            zscore = double.IsNaN(pLast) ? double.NaN : Utils.zscore(pStats.Mean, pStats.StandardDeviation, pLast);
        }

        private void materialize(double pLast, DescStats pStats)
        {
            last = pLast;
            dev = pStats.StandardDeviation;
            count = pStats.Count;
            mean = pStats.Mean;
            max = pStats.Maximum;
            min = pStats.Minimum;
            variance = pStats.Variance;
            wma = double.NaN;
            kurtosis = pStats.Kurtosis;
            skewness = pStats.Skewness;
            sum = pStats.Sum;
            zscore = double.IsNaN(pLast) ? double.NaN : Utils.zscore(pStats.Mean, pStats.StandardDeviation, pLast);
        }

        private void materialize(Bar.Metric pM)
        {
            last = measureSelector(pM);
            dev = pM.StandardDeviation;
            count = pM.Count;
            mean = pM.Mean;
            max = pM.Maximum;
            min = pM.Minimum;
            variance = pM.Variance;
            wma = double.NaN;
            kurtosis = pM.Kurtosis;
            skewness = pM.Skewness;
            //sum = pM._sum;
      //      zscore = pM.zscore(measureSelector(pM));
        }

        //public override List<FeatureServiceEntry> getFeatures(string pPrefix, int pDepth, bool pHidden) => (new FeatureHelper(this)).getFeatures(this, pPrefix, pDepth, pHidden);
     //   public override List<FeatureServiceEntry> getFeatures(string pPrefix, int pDepth, bool pHidden) => FeatureHelper.getFeatures(this, pPrefix, pDepth, pHidden);
    }
}


