using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Cramos;

namespace Cramos
{
    public class AskVolume1P : MicroMetric
    {

        public const ID TAG = ID.ASKVOLUME1P;
        public override EXU.TYPE feeds => EXU.TYPE.MOB;
        
        public override double DEFAULT => double.NaN;

        public AskVolume1P() : base(TAG) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {

            //if (this.orderbook.topChanged)
            //push(pX.id, pX.getArrivalTime(), orderbook.askVolume(0.01));
            //push(pX.id, pX.getArrivalTime(), MarketMetrics.(orderbook.GetView(20).Asks));
            return null;
        }
    }
}
