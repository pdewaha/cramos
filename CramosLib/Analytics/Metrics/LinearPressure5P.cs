using Cramos;
using CryptoExchange.Net.CommonObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class LinearPressure5P : MicroMetric
    {
        public const ID TAG = ID.LINEARPRESSURE_5P;
        public override EXU.TYPE feeds => EXU.TYPE.MOB;
        
        public override double DEFAULT => double.NaN;
        public LinearPressure5P() : base(TAG) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            
                //push(pX.id, pX.datetime, orderbook.linearPressure(5));
            return push(pX.id, pX.clientTS, MarketMetrics.GetLinearPressure(pI.orderbook.GetView(5)));

        }
    }
}
