using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{

    public class OpenInterests : MicroMetric
    {
        public const ID TAG = ID.OPENINTERESTS;
     
        public override EXU.TYPE feeds => EXU.TYPE.STATISTICS;
        
        public override double DEFAULT => double.NaN;
        public OpenInterests() : base(TAG) { }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {             
            return this.push(pX.id, pX.clientTS, pX.openInterest);
        }
    }
}
