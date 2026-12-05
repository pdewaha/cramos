using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class NetVelocity : MicroMetric
    {
        public const ID TAG = ID.NETVELOCITY;
        public override EXU.TYPE feeds => EXU.TYPE.MBP1;
        public override double DEFAULT => 0;
         

        public NetVelocity() : base(TAG) { }


        private EXU last;
 

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI,   EXU pX)
        {
            double delta = 0;
            
            if (last != null)
            {
                delta = (pX.bidSize - this.last.bidSize) - (pX.askSize - this.last.askSize);
            }            

            this.last = pX;

            return this.push(pX.id, pX.clientTS, delta);
        }
    }
}
