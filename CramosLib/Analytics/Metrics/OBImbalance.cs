using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Framework.Analytics.Metrics
{
    public class OBOImbalance : MicroMetric
    {
        // Note: Assuming ID.LINEARPRESSURE_1P is repurposed for Imbalance if ID.IMBALANCE is not in your enum
        // If you have ID.BOOK_IMBALANCE, please update the TAG accordingly.
        public const ID TAG = ID.OBIMBALANCE;
        public override EXU.TYPE feeds => EXU.TYPE.MOB | EXU.TYPE.MBP1;
        
        public override double DEFAULT => 0.0;

        public OBOImbalance() : base(TAG) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            if (pI.orderbook.topChanged && pI.orderbook.isValid)
            {
                var fView = pI.orderbook.GetView(1);
                double bidSize = fView.Bids[0].Volume;
                double askSize = fView.Asks[0].Volume;
                double total = bidSize + askSize;

                if (total <= 0)
                    return null;

                double imbalance = (bidSize - askSize) / total;
                return this.push(pX.id, pX.clientTS, imbalance);
            }

            return null;
        }
    }
}
