using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Framework.Analytics.Metrics
{

    public class SimpleAskSlippage : SlippageMetric
    { 
        public SimpleAskSlippage() : base(ID.SIMPLEASKSLIPPAGE) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            if (pI.orderbook.topChanged && pI.orderbook.isValid)
            {
                var fView = pI.orderbook.GetView(1);
                double topSize = fView.Asks[0].Volume;

                // For Ask Slippage (someone buying), we look at typical Buy sizes
                double currentClip = ResolveDynamicClip(pI, ID.BUYSIZE);

                // Slippage is 1 tick if the typical buy would sweep the current top level
                double slippage = (topSize < currentClip) ? 0.0001/*pAsset.tickSize */: 0.0;

                return this.push(pX.id, pX.clientTS, slippage);
            }
            return null;
        }
    }

    /// <summary>
    /// Estimates slippage for aggressive sells. Uses SELLSIZE as the dynamic clip.
    /// </summary>
    public class SimpleBidSlippage : SlippageMetric
    {

        public SimpleBidSlippage() : base(ID.SIMPLEBIDSLIPPAGE) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            if (pI.orderbook.topChanged && pI.orderbook.isValid)
            {
                var fView = pI.orderbook.GetView(1);
                double topSize = fView.Bids[0].Volume;

                // For Bid Slippage (someone selling), we look at typical Sell sizes
                double currentClip = ResolveDynamicClip(pI, ID.SELLSIZE);

                double slippage = (topSize < currentClip) ? 0.0001 /*pAsset.tickSize*/ : 0.0;
                return this.push(pX.id, pX.clientTS, slippage);
            }
            return null;
        }
    }

    public abstract class SlippageMetric : MicroMetric
    {
        protected double _fallbackClipSize = 10.0;
        public override EXU.TYPE feeds => EXU.TYPE.MOB | EXU.TYPE.MBP1;
        
        public override double DEFAULT => 0.0;

        protected SlippageMetric(ID pId) : base(pId) { }

        /// <summary>
        /// Resolves the current "Typical" trade size using the 100-sample rolling mean.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected double ResolveDynamicClip(Instrument pI, ID pTargetId)
        {
            // Accessing the peer metric's rolling 100-sample statistics
            var target = pI.metrics.get(pTargetId);

            // Check if the metric and its rolling window exist
            if (target == null || target.stat100 == null)
                return _fallbackClipSize;

            double dynamicMean = target.stat100.Mean;

            // Use the dynamic mean if valid and non-zero, otherwise use fallback
            if (double.IsNaN(dynamicMean) || dynamicMean < 1.0)
                return _fallbackClipSize;

            return dynamicMean;
        }
    }


}
