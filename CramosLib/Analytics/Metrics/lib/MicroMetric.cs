 
using CryptoExchange.Net;
using Dapper.Contrib.Extensions;
using MathNet.Numerics.Statistics;
using Newtonsoft.Json;
using Npgsql.Internal;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using static TorchSharp.torch.distributions.constraints;

namespace Cramos
{
    // [JsonObject] forces serialization as a standard object (properties/fields)
    // instead of a collection (array), preventing the call to GetEnumerator().
    [JsonObject]
    [JsonConverter(typeof(MicroMetricConverter))]
    abstract public partial class MicroMetric : /*IFeedReceiver,*/  IStatsDescription
    {
        public enum ID
        {
            TRADEDELAY = 0,
            OBDELAY = 1,
            BUYPRICE = 2,
            SELLPRICE = 3,
            L_LIQS = 4,
            S_LIQS = 5,
            NETVELOCITY = 6,
            FFEES = 7,
            OPENINTERESTS = 8,
            SPREAD = 9,
            MARKPRICE = 10,
            INDEXPRICE = 11,
            BUYSIZE = 12,
            SELLSIZE = 13,
            MIDPRICE = 14,
            MICROPRICE = 15,
            MICROPRICE5 = 16,
            BIDVOLUME1P = 17,
            ASKVOLUME1P = 18,
            AVGASKSLIPPAGE = 19,
            AVGBIDSLIPPAGE = 20,
            LINEARPRESSURE_5P = 21,
            LINEARPRESSURE_1P = 22,
            TRADEVOL = 23,
            NETVOL = 24,
            TRADEPRICE = 25,
            OBIMBALANCE = 26,
            SIMPLEASKSLIPPAGE = 27,
            SIMPLEBIDSLIPPAGE = 28,

       //     SESSIONPROGRESS = 29

        }

        public ID id;

        [JsonIgnore]
        public (long ts, double val) Last => this._last;

   

        [JsonProperty]
        private (long ts, double val) _last = (0, double.NaN);

 
        [JsonIgnore]
        public abstract EXU.TYPE feeds { get; }

        [JsonIgnore]
        public abstract double DEFAULT { get; }

        [JsonIgnore]
        public virtual EXU.TYPE triggers => feeds;

        public static bool MONTECARLO = false;
        public static bool RUNNING_STATS = true;
        public static bool HISTORIZE = true;
        public static bool SUBSAMPLING = false;

        public ulong? lastID;
        public long Count;
        public long Statsed;
        public bool enabled;


        [JsonProperty]
        protected FastParallelBuffer buffer;

        public MoveStats stat100;
        public MoveStats stat1000;

        public FastParallelBuffer getBuffer() => this.buffer;

        protected MicroMetric(ID pID)
        {
            this.id = pID;
            this.enabled = true;
        }

 

        public void init(ulong? pLastID, int pCapacity = Settings.MicroMetricDepth)
        {
            this.lastID = pLastID;
            buffer = new FastParallelBuffer(pCapacity);
            stat100 = new MoveStats(100);
            stat1000 = new MoveStats(1000);
        }

        public void init(ulong pLastID, List<(long ts, double value)> pData)
        {
            Log.debug("MicroMetrics", "Initing metric (" + id + ") with (" + pData.Count + ") samples");
            foreach (var p in pData.OrderBy(x => x.ts))
                push(pLastID, p.ts, p.value, true);
            
        }


        [OnDeserialized]
        internal void OnDeserializedMethod(StreamingContext context)
        {

            // Re-init stats if they were not serialized
            if (stat100 == null) stat100 = new MoveStats(100);
            if (stat1000 == null) stat1000 = new MoveStats(1000);
        }

        protected bool throttle(EXU pX, int pThs = 50)
        {
            return MONTECARLO && pX.serverTS % (pThs << 4) != 0;
        }

        public bool isValid()
        {
            return (enabled = false) || this.stat100 != null && this.stat1000 != null && this.buffer.Count > 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected double? push(ulong pID, long pTS, double pValue, bool pInitMode = false)
        {
            this.Count++;
            this.lastID = pID;

            this._last = (pTS, pValue);

            

            if (HISTORIZE || pInitMode)
            {                                
                buffer.Push(pTS, pValue);
            }



            if (RUNNING_STATS)
            {
                if (pInitMode == false && SUBSAMPLING && (
                    ((pTS / Settings.NanosPerTick) >> 5) % 30 != 0 ||
                    (pTS - this._last.ts) > Settings.NanosPer100Microseconds
                ))
                {
                    return pValue;
                }

                stat100.Push(pValue);

                if (Settings.ENABLE_MICROMETRIC_1000_STATS)
                    stat1000.Push(pValue);

                Statsed++;
            }

            return pValue;
        }



        abstract public double? receiveFeed(Asset pAsset, Instrument pI, EXU pX);
 
    }
}