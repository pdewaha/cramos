using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class BuySize : MicroMetric
    {
        public const ID TAG = ID.BUYSIZE;
        public override EXU.TYPE feeds => EXU.TYPE.TRADE;
        
        public override double DEFAULT => 0;
        public BuySize() : base(TAG) { }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            if (pX.side == EXU.SIDE.Bid)
                return this.push(pX.id, pX.clientTS, pX.size);

            return null;
        }
    }
}
