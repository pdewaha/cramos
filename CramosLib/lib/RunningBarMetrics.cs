using MathNet.Numerics.Statistics;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    /// <summary>
    /// Live aggregator for Microstructure metrics. 
    /// Marked as a DataContract for serialization compatibility.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public class RunningBarMetrics
    {
        /// <summary>
        /// The raw MathNet RunningStats objects. 
        /// We ignore these in JSON because they are complex objects; 
        /// we typically only care about the exported snapshots in the Bar.
        /// </summary>
        [JsonProperty]
        private RunningStats[] metrics;

        public RunningBarMetrics(int pMicroMetricCount)
        {
            this.metrics = new RunningStats[pMicroMetricCount];
            for (int i = 0; i < pMicroMetricCount; i++)
            {
                this.metrics[i] = new RunningStats();
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void push(MicroMetric.ID pID, double pV)
        {
            this.metrics[(int)pID].Push(pV);
        }

        /// <summary>
        /// Transfers the current state of the live metrics into a Bar's fixed storage.
        /// </summary>
        public void SnapshotInto(Bar pBar)
        {
            // Ensure the bar's metrics registry is initialized
            if (pBar.metrics == null) return;

            for (int i = 0; i < metrics.Length; i++)
            {
                var source = this.metrics[i];
                ref var target = ref pBar.metrics[i];

                if (source.Count > 0)
                {
                    target.Count = (long)source.Count;
                    target.Mean = source.Mean;
                    target.Minimum = source.Minimum;
                    target.Maximum = source.Maximum;
                    target.Variance = source.Variance;
                    target.StandardDeviation = source.StandardDeviation;
                    target.Skewness = source.Skewness;
                    target.Kurtosis = source.Kurtosis;
                }
            }
        }

        /// <summary>
        /// Clears the accumulators for the next bar period.
        /// </summary>
        public void Reset()
        {
            for (int i = 0; i < this.metrics.Length; i++)
                this.metrics[i].Clear();
        }
    }
}