using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using static MemoryPack.MemoryPackSerializer;

namespace Cramos
{
    public partial class Bars
    {
        public void dumpMetrics(int pWhich = 1)
        {
            if (pWhich < 0 || pWhich >= this.Count())
            {
                Log.console($"[DumpMetrics Error] Index {pWhich} is out of bounds (Count: {this.Count()}).");
                return;
            }

            var bar = this[pWhich];
            if (bar == null) return;

            string title = pWhich == 0 ? "HEAD (Live Accumulators)" : $"Bar Index {pWhich} (Historical Snapshot)";
            Log.console($"[Metrics Dump - {title}]");
            Log.console("  " + new string('=', 155));
            Log.console(string.Format("  {0,-30} | {1,-8} | {2,-12} | {3,-12} | {4,-12} | {5,-12} | {6,-12} | {7,-12} | {8,-12}",
                "Metric Name", "Count", "Mean", "StdDev", "Variance", "Skew", "Kurt", "Min", "Max"));
            Log.console("  " + new string('-', 155));

            // Determine if we are pulling live data or historical snapshot data

            var targetMetrics = bar.metrics;
          

            if (targetMetrics == null)
            {
                Log.console("  No metrics found for this bar.");
                return;
            }

            for (int i = 0; i < targetMetrics.Length; i++)
            {
                ref var m = ref targetMetrics[i];

                // Convert index to Enum name for readability
                string metricName = Enum.IsDefined(typeof(MicroMetric.ID), i)
                    ? ((MicroMetric.ID)i).ToString()
                    : $"Unknown_{i}";

                Log.console(string.Format("  {0,-30} | {1,-8} | {2,12:F4} | {3,12:F4} | {4,12:F4} | {5,12:F4} | {6,12:F4} | {7,12:F4} | {8,12:F4}",
                    metricName,
                    m.Count,
                    m.Mean,
                    m.StandardDeviation,
                    m.Variance,
                    m.Skewness,
                    m.Kurtosis,
                    m.Minimum,
                    m.Maximum));
            }

            Log.console("  " + new string('=', 155));
        }
        public void dump(string label = "")
        {
            var header = string.IsNullOrEmpty(label) ? $"[Bars Dump - {_strategy.Name}]" : $"[Bars Dump - {label} ({_strategy.Name})]";
            Log.console(header);
            Log.console($"  - Total Bars in Buffer: {this.Count()}");
            Log.console($"  - Current Accumulator: {_currentAccumulator:F2}");

            // Log strategy-specific thresholds via reflection
            var fields = _strategy.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (var f in fields)
            {
                Log.console($"  - Strategy {f.Name}: {f.GetValue(_strategy)}");
            }

            Log.console("  " + new string('=', 110));
            Log.console(string.Format("  {0,-5} | {1,-23} | {2,-23} | {3,-10} | {4,-10} | {5,-10} | {6,-10} | {7,-6}",
                "Idx", "Start Date", "Stop Date", "Open", "High", "Low", "Close", "Trades"));
            Log.console("  " + new string('-', 110));

            int limit = Math.Min(20, this.Count());
            for (int i = 0; i < limit; i++)
            {
                var b = this[i];
                if (b == null) continue;

                // Helper to convert nano TS to readable string
                string startStr = b.startTS > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(b.startTS / 1_000_000).DateTime.ToString("yyyy-MM-dd HH:mm:ss.fff") : "N/A";
                string stopStr = b.stopTS > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(b.stopTS / 1_000_000).DateTime.ToString("yyyy-MM-dd HH:mm:ss.fff") : "In-Progress";

                Log.console(string.Format("  {0,-5} | {1,-23} | {2,-23} | {3,-10:F2} | {4,-10:F2} | {5,-10:F2} | {6,-10:F2} | {7,-6}",
                    i == 0 ? "Head" : i.ToString(),
                    startStr,
                    stopStr,
                    b.Open,
                    b.High,
                    b.Low,
                    b.Close,
                    b.Trades));
            }
            Log.console("  " + new string('=', 110));
        }
    }
}
