
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Tensorflow;

namespace Cramos
{
    public class SellPrice : MicroMetric
    {
        public const ID TAG = ID.SELLPRICE;
        public override EXU.TYPE feeds => EXU.TYPE.TRADE; 
        
        public override double DEFAULT => double.NaN;


        public SellPrice() : base(TAG) { }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            if (pX.side == EXU.SIDE.Ask)
                return this.push(pX.id, pX.clientTS, pX.price);

            return null;
        }
    }
}
