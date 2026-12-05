using Cramos;
using CryptoExchange.Net.CommonObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class LinearPressure1P : MicroMetric
    {   
        public const ID TAG = ID.LINEARPRESSURE_1P;

        public override EXU.TYPE feeds => EXU.TYPE.MOB;
        
        public override double DEFAULT => double.NaN;
        public LinearPressure1P() : base(TAG) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {      
            if (pI.orderbook.topChanged && pI.orderbook.isValid)
            {
                return push(pX.id, pX.clientTS, MarketMetrics.GetLinearPressure(pI.orderbook.GetView(1)));
            }          
            
            return null;            
        }
    }
}
