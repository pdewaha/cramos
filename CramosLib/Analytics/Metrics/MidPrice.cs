using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class MidPrice : MicroMetric
    {
        
        public const ID TAG = ID.MIDPRICE;

        public override EXU.TYPE feeds => EXU.TYPE.MOB | EXU.TYPE.MBP1;
        public override double DEFAULT => double.NaN;
        public MidPrice() : base(TAG) { }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        { 
            if (pI.orderbook.topChanged && pI.orderbook.isValid) 
            {
                var fView = pI.orderbook.GetView(1);
                var midprice = (fView.Asks[0].Price + fView.Bids[0].Price) / 2d;

                return this.push(pX.id, pX.clientTS, midprice);
            }

            return null;
        }
    }
}
