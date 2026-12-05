using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Strategies
{
    public class MicroTrendTA : TA
    {
        public MicroTrendTA(MicroMetric.ID pMM, Instrument.LENSE pResolution, int? pLen) : base(pMM, pResolution, pLen)
        {

        }

        [Feature]
        public double strength { get; set; }

        [Feature]
        public double direction { get; set; }

      

        //    public override List<FeatureServiceEntry> getFeatures(string pPrefix, int pDepth, bool pHidden) => FeatureHelper.getFeatures(this, pPrefix, pDepth, pHidden);
    }
}
