using Newtonsoft.Json;
using System;
using System.Runtime.CompilerServices;

namespace Cramos
{
    /// <summary>
    /// Measures the progress of the current trading session by counting active hour slots.
    /// Returns the total number of distinct hours (1.0 to 23.0) that have seen trade activity.
    /// Provides essential "Circadian" context for ML models to identify session-specific regimes.
    /// </summary>
    /// 
    /*
    public class SessionProgress : MicroMetric
    {
        public const ID TAG = ID.SESSIONPROGRESS;

        // Metric responds to both trades (activity) and status (session boundaries)
        [JsonIgnore]
        public override EXU.TYPE feeds => EXU.TYPE.TRADE | EXU.TYPE.STATUS;

        [JsonIgnore]
        public override double DEFAULT => 0.0;

        [JsonIgnore]
        

        private const long NANOS_PER_HOUR = 3_600_000_000_000L;

        [JsonProperty]
        private bool _isTrading = false;

        [JsonProperty]
        private readonly byte[] _activeHours = new byte[24];

        [JsonProperty]
        private int _totalActiveHours = 0;

        public SessionProgress() : base(TAG) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            // 1. EXCHANGE STATE MACHINE
            if (pX.type == EXU.TYPE.STATUS)
            {
                EXU.Status status = pX.status;

                if (status == EXU.Status.Trading)
                {
                    _isTrading = true;
                }
                else if (status == EXU.Status.Close ||
                         status == EXU.Status.Halt ||
                         status == EXU.Status.NotAvailableForTrading ||
                         status == EXU.Status.PreClose)
                {
                    // The exchange has closed or halted: Reset the activity mask
                    _isTrading = false;
                    _totalActiveHours = 0;
                    Array.Clear(_activeHours, 0, 24);
                }
                return null;
            }

            // 2. ACTIVITY MEASUREMENT (Counting Distinct Hour Slots)
            if (pX.type == EXU.TYPE.TRADE)
            {
                // If the exchange is not explicitly in a Trading state, we stay at 0
                if (!_isTrading)
                {
                    return this.push(pX.id, pX.serverTS, 0.0);
                }

                // Determine which UTC hour slot this trade belongs to (0-23)
                int hourIndex = (int)((pX.serverTS / NANOS_PER_HOUR) % 24);

                // If this is the first trade seen in this hour slot for this session, increment count
                if (_activeHours[hourIndex] == 0)
                {
                    _activeHours[hourIndex] = 1;
                    _totalActiveHours++;
                }

                // Return the integer count of active hours (e.g., 1.0, 2.0 ... 23.0)
                return this.push(pX.id, pX.serverTS, (double)_totalActiveHours);
            }

            return null;
        }
    }*/
}