using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Cramos;

namespace Cramos
{
    public class BidVolume1P : MicroMetric
    {
        public const ID TAG = ID.BIDVOLUME1P;
        public override EXU.TYPE feeds => EXU.TYPE.MOB;
        
        public override double DEFAULT => 0;

        public BidVolume1P() : base(TAG) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            return null;
   
           /* if (this.orderbook.topChanged)
                push(pX.id, pX.getArrivalTime(), orderbook.bidVolume(0.01));            */
        }
    }
}
