using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public static class MarketMetrics
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double GetLinearPressure(FastBookView view)
        {
            if (view.Bids.Count == 0 || view.Asks.Count == 0) return double.NaN;

            double bidsWeighted = 0;
            double asksWeighted = 0;

            // Using Span-like iteration for speed
            for (int i = 0; i < view.Bids.Count; i++)
                bidsWeighted += view.Bids.Array[view.Bids.Offset + i].Volume / (double)(i + 1);

            for (int i = 0; i < view.Asks.Count; i++)
                asksWeighted += view.Asks.Array[view.Asks.Offset + i].Volume / (double)(i + 1);

            return asksWeighted == 0 ? double.NaN : bidsWeighted / asksWeighted;
        }

        public static double GetDeepMicroPrice(FastBookView view)
        {
            double totalVol = 0;
            double vwapSum = 0;

            for (int i = 0; i < view.Bids.Count; i++)
            {
                var lvl = view.Bids.Array[view.Bids.Offset + i];
                totalVol += lvl.Volume;
                vwapSum += (lvl.Price * 1e-9) * lvl.Volume;
            }
            for (int i = 0; i < view.Asks.Count; i++)
            {
                var lvl = view.Asks.Array[view.Asks.Offset + i];
                totalVol += lvl.Volume;
                vwapSum += (lvl.Price * 1e-9) * lvl.Volume;
            }

            return totalVol == 0 ? double.NaN : vwapSum / totalVol;
        }

        public static double GetSlippage(ArraySegment<PriceLevel> levels, double targetSize)
        {
            if (levels.Count == 0) return double.NaN;

            double remaining = targetSize;
            var startPx = levels.Array[levels.Offset].Price;
            var endPx = startPx;

            for (int i = 0; i < levels.Count; i++)
            {
                var lvl = levels.Array[levels.Offset + i];
                endPx = lvl.Price;
                remaining -= lvl.Volume;
                if (remaining <= 0) break;
            }

            if (remaining > 0) return double.NaN;

            double s = startPx * 1e-9;
            double e = endPx * 1e-9;
            return Math.Abs((e - s) / s);
        }
    }

}
