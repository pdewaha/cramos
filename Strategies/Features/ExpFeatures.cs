using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Strategies
{
    public class ExpFeatures : FeatureContainer
    {
        public TA buys { get; init; }
        public TA sells { get; init; }
        public TA spread { get; init; }


        public ExpFeatures(Instrument.LENSE pResolution)
        {
            sells = new TA(MicroMetric.ID.SELLSIZE, pResolution);
            buys = new TA(MicroMetric.ID.BUYSIZE, pResolution);
            spread = new TA(MicroMetric.ID.BUYSIZE, pResolution);
        }


        [Feature()]
        public double sellSize => this.sells.sum;

        [Feature()]
        public double buySize => this.buys.sum;

        [Feature()]
        public double sellRate => this.sells.count;

        [Feature()]               
        public double buyRate => this.buys.count;

        [Feature()]
        public double spreadA => this.spread.mean;

    

        //  public override List<FeatureServiceEntry> getFeatures(string pPrefix, int pDepth, bool pHidden) => FeatureHelper.getFeatures(this, pPrefix, pDepth, pHidden);
    }
}

/*
  * 
  *         TRADEDELAY,
            OBDELAY,
            BUYPRICE,
            SELLPRICE,
            L_LIQS,
            S_LIQS,
            OBLOAD,
            FFEES,
            OPENINTERESTS,
            SPREAD,
            MARKPRICE,
            INDEXPRICE,
            BUYSIZE,
            SELLSIZE,
            MIDPRICE,
            MICROPRICE,
            MICROPRICE5,
            BIDVOLUME1P,
            ASKVOLUME1P,
            AVGBUYSLIPPAGE,
            AVGSELLSLIPPAGE,
            LINEARPRESSURE_5P,
            LINEARPRESSURE_1P,
            TRADEVOL,
            TRADEPRICE
    */