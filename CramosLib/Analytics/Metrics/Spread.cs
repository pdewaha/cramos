using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class Spread : MicroMetric
    {
        
        public const ID TAG =  ID.SPREAD;
        public override EXU.TYPE feeds => EXU.TYPE.MOB | EXU.TYPE.MBP1;
        public override double DEFAULT => double.NaN;


        public Spread() : base(TAG) { }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        { 
            if (pI.orderbook.topChanged && pI.orderbook.isValid)
            {
                var fView = pI.orderbook.GetView(1);
                var spread = (fView.Asks[0].Price - fView.Bids[0].Price);

                return this.push(pX.id, pX.clientTS, spread);
            }

            return null;
        }
    }
}
