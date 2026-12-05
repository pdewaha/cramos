using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{

    public class IndexPrice : MicroMetric
    {
        public const ID TAG = ID.INDEXPRICE;
        public override EXU.TYPE feeds => EXU.TYPE.NONE;
        
        public override double DEFAULT => double.NaN;

        public IndexPrice() : base(TAG) { }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            return null;
        }
    }

}
