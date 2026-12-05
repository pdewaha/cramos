using SharpLearning.Metrics.Classification;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class MicroPrice5 : MicroMetric
    {
        public const ID TAG = ID.MICROPRICE5;
        public override EXU.TYPE feeds => EXU.TYPE.MOB;
        
        public override double DEFAULT => double.NaN;
        public MicroPrice5() : base(TAG) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {            
            return this.push(pX.id, pX.clientTS, MarketMetrics.GetDeepMicroPrice(pI.orderbook.GetView(5)));
        }
    }
}
