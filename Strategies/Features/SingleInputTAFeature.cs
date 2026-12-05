using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Strategies
{
    public class SingleInputTAFeature : FeatureContainer
    {
        public const int ROUNDING = 4;

        private MicroMetric.ID mm;
        private Instrument.LENSE? res;
        private int? len;
        private tinet.indicator indicator;

        public SingleInputTAFeature(tinet.indicator pIndicator, MicroMetric.ID pMM, Instrument.LENSE pResolution, int? pLen = null, int pPeriod=10, Func<Bar.Metric, double> pSelector=null)
        {
            this.res = pResolution;
            this.indicator = pIndicator;
            this.len = pLen;
            this.mm = pMM;

            var period = pPeriod;
 
            if (pLen.HasValue == false)
                throw new Exception("Need length of TA Feature)");
                
            ta = new TA(this.mm, this.res.Value, this.len, x => this.indicators.executeSimple(this.indicator, period, period, Math.Max(period, this.len.Value), x), pSelector);
        }

        public TA ta { get; init; }


        [Feature()]
        public double value => Math.Round(this.ta.last, ROUNDING);
   
        [Feature()]
        public double variance => Math.Round(this.ta.variance, ROUNDING);
        
        [Feature()]
        public double mean  => Math.Round(this.ta.mean, ROUNDING);

        [Feature()]
        public double zscore => Math.Round(this.ta.zscore, ROUNDING);

        public override void receiveFeed(Asset pAsset, Instrument i, EXU pUpdate)
        {
        }

        //      public override List<FeatureServiceEntry> getFeatures(string pPrefix, int pDepth, bool pHidden) => FeatureHelper.getFeatures(this, pPrefix, pDepth, pHidden);
    }
}
