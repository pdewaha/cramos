using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class OBDelay : MicroMetric
    {
        public const ID TAG = ID.OBDELAY;
        public override EXU.TYPE feeds => EXU.TYPE.MOB | EXU.TYPE.MBP1;
        
        public override double DEFAULT => double.NaN;
        public OBDelay() : base(TAG) { }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
        /*    if (this.throttle(pX))
                return;*/

             return this.push(pX.id, pX.clientTS, pX.delay);
        }
    }
}
