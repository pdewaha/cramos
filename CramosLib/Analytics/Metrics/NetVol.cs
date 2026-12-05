using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class NetVol : MicroMetric
    {
        public const ID TAG = ID.NETVOL;
        public override EXU.TYPE feeds => EXU.TYPE.TRADE;
        public override double DEFAULT => 0;


        public NetVol() : base(TAG) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI,   EXU pX)
        {
            return this.push(pX.id, pX.clientTS,  (pX.side==EXU.SIDE.Bid ? 1 : -1)*Math.Abs(pX.size));                
        }
    }
}
