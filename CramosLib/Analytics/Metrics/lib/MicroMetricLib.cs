using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public abstract partial class MicroMetric
    {

        public double Velocity(long pNanos)
        {
            // Accessing through 'this.buffer' as requested
            var buffer = this.buffer;

            // We need at least 2 points to calculate a slope/rate of change
            if (buffer == null || buffer.Count < 2)
                return 0;

            // 1. Get the latest snapshot (Now)
            var latest = buffer.Last();
            long tNow = latest.ts;
            double vNow = latest.val;

            // 2. Find the point-in-time snapshot (Past)
            long targetTs = tNow - pNanos;

            // We use your existing FindFirstIndexSince to get the logical index
            // This is O(log N) due to your binary search implementation
            int logicalPastIndex = buffer.FindFirstIndexSince(targetTs);

            // If the window is larger than the buffer, or target is not found, 
            // fall back to the oldest available sample
            if (logicalPastIndex <= 0) 
                logicalPastIndex = 0;

            // 3. Retrieve the past sample values
            var past = buffer.GetSampleAtLogicalIndex(logicalPastIndex);
            long tPast = past.ts;
            double vPast = past.val;

            // 4. Calculate the real Delta T in seconds
            double dt = (double)(tNow - tPast) / Settings.NanosPerSecond; // Divide to seconds

            // 5. Guard against divide-by-zero (bursts with identical timestamps)
            if (dt < 0.0000001) return 0;

            // 6. Return Rate of Change: (ValueNow - ValuePast) / TimeDelta
            return (vNow - vPast) / dt;
        
        }
    }
}
