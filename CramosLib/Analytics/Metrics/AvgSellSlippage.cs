using Cramos;
using CryptoExchange.Net.CommonObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class AvgBidSlippage : MicroMetric
    {
        public const ID TAG = ID.AVGBIDSLIPPAGE;
        public override EXU.TYPE feeds => EXU.TYPE.MOB;
        
        public override double DEFAULT => double.NaN;

        public AvgBidSlippage() : base(TAG) { }

        double last = double.NaN;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            if (pI.orderbook.isValid == false)
                return null;
       
            var mean = pI.metrics.get(ID.SELLSIZE).stat100.Mean;

            if (double.IsNaN(mean) == false && mean != last)
            {
                last = mean;
                return push(pX.id, pX.clientTS, MarketMetrics.GetSlippage(pI.orderbook.GetView(10).Bids, mean));               
            }

            return null;
        }
    }
}
