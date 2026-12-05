using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class BuyPrice : MicroMetric
    {
        public const ID TAG = ID.BUYPRICE;
        public override EXU.TYPE feeds => EXU.TYPE.TRADE;
        
        public override double DEFAULT => double.NaN;
        public BuyPrice() : base(TAG) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            if (pX.side == EXU.SIDE.Bid)
                return this.push(pX.id, pX.clientTS, pX.price);

            return null;
        }
    }
}
