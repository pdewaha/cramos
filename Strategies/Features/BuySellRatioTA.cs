using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Strategies
{
    public class BuySellRatioTA : FeatureContainer
    {
        private Instrument.LENSE? res;
        private int? len;

        public BuySellRatioTA(Instrument.LENSE pResolution, int? pLen=null)
        {
            this.res = pResolution;
            this.len = pLen;

            sellVol = new TA(MicroMetric.ID.SELLSIZE, this.res.Value, this.len,null/*, static x => x.sum*/);
            buyVol = new TA(MicroMetric.ID.BUYSIZE, this.res.Value, this.len, null/*, static x => x.sum*/);

            sells = new TA(MicroMetric.ID.SELLSIZE, this.res.Value, this.len, null/*, static x => x.count*/);
            buys = new TA(MicroMetric.ID.BUYSIZE, this.res.Value, this.len, null/*, static x => x.count*/);

            volTA = new TA(MicroMetric.ID.TRADEVOL, this.res.Value, this.len, null/*, static x => x.count*/); 
        }

        public TA buyVol { get; init; }
        public TA sellVol { get; init; }
        public TA buys { get; init; }
        public TA sells { get; init; }
        public TA volTA { get; init; }

        [Feature()]
        public double sizeRatio => Math.Round(double.IsNaN(this.sellVol.sum) ? double.NaN : this.buyVol.sum / this.sellVol.sum, 4);

        [Feature()]
        public double volRatio => Math.Round(double.IsNaN(this.sells.sum) ? double.NaN : this.buys.sum / this.sells.sum, 4);

        [Feature()]
        public double vol => Math.Round(this.volTA.zscore, 4);

        public override void receiveFeed(Asset pAsset, Instrument i, EXU pUpdate)
        {
        }


        //  public override List<FeatureServiceEntry> getFeatures(string pPrefix, int pDepth, bool pHidden) => FeatureHelper.getFeatures(this, pPrefix, pDepth, pHidden);
    }
}
