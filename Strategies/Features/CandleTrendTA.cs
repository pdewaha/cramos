using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Strategies
{
    public class CandleTrendTA : TA
    {
        public CandleTrendTA(MicroMetric.ID pMM, Instrument.LENSE pResolution, int? pLen) : base(pMM, pResolution, pLen)
        {
        }

        [Feature(hidden =false)]
        public IFeatureContainer microTrend => new MicroTrendTA(this.mm, this.lense.Value, this.len);

        [Feature]
        public double strength { get; set; }

        [Feature(hidden =true)]
        public double direction { get; set; }
 /*

        public override List<FeatureServiceEntry> getCustomFunctions()
        {
            var result =  base.getCustomFunctions();

            result.Add(new FeatureServiceEntry() { name = "Zeroed", func = (a, i, x) => 0d } );

            return result;
        }
 */
    //    public override List<FeatureServiceEntry> getFeatures(string pPrefix, int pDepth, bool pHidden) => FeatureHelper.getFeatures(this, pPrefix, pDepth, pHidden);
    }
}
