using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using static Cramos.Pump;
using MemoryPack;
using Terminal.Gui;
using Tensorflow;
using System.Collections;
using Plotly.NET.TraceObjects;

namespace Cramos
{

    [MemoryPackable]
    public partial class OBCS
    {
        public (double price, double size)[] asks;
        public (double price, double size)[] bids;
    }

    public static class OBTools
    {
        /*
        public static bool DEBUG = false;

        public static bool OPTIMIZE_OB_CHANGES = true;

        public static long TIMESLACK_uS = 1000;

        private static long input;
        private static long output;


        public static List<EXU> collectBatch(IEnumerator<TardisCSVEntry> pQueue, long pSequence)
        {
            var asks = new Dictionary<double, double>();
            var bids = new Dictionary<double, double>();

            if (pQueue.Current is TardisCSVOrderbook == false)
                return null;

            var firstItem = pQueue.Current as TardisCSVOrderbook;

            var lts = firstItem.getLocalTimestamp();
            var ts = firstItem.getTimestamp();
            var isSnapshot = firstItem.is_snapshot;

           

            bool goOn = false;
            do
            {
          
                var item = pQueue.Current as TardisCSVOrderbook;

                if (DEBUG)
                {
                    Log.console(item.side.PadRight(10) + "PRICE " + item.price.R(6).PadLeft(10) + " AMOUNT: " + item.amount.R(6).PadLeft(10) + "\t" + item.getLocalTimestamp() + " (" + item.local_timestamp + ") is snap (" + item.is_snapshot + ")");
                }

                if ((isSnapshot && item.amount != 0) || isSnapshot == false)
                {
                    input++;

                    if (item.side == "ask")
                    {

                        asks[item.price] = item.amount;
                    }
                    else
                    {
                        bids[item.price] = item.amount;
                    }
                }

                goOn = pQueue.MoveNext() && pQueue.Current is TardisCSVOrderbook;
                goOn = goOn && (isSnapshot == (pQueue.Current as TardisCSVOrderbook).is_snapshot);
                goOn = goOn && ((isSnapshot && lts == pQueue.Current.getLocalTimestamp()) || ((isSnapshot == false && pQueue.Current.getLocalTimestamp() <= lts.AddMicroseconds(TIMESLACK_uS))));

            } while (goOn);

            var obcs = new OBCS()
            {
                asks = asks.Select(x => (x.Key, x.Value)).ToArray(),
                bids = bids.Select(x => (x.Key, x.Value)).ToArray()
            };

            if (isSnapshot && obcs.asks.Count() > 0 && obcs.bids.Count() > 0)
            {
                var minAsk = obcs.asks.Min(x => x.Item1);
                var maxBid = obcs.bids.Max(x => x.Item1);

                if (minAsk < maxBid)
                {
                    throw new Exception("Incoherent Orderbook request minAsk (" + minAsk + ") vs maxBid (" + maxBid + ") starting at seq (" + firstItem.sequence + ")");
                }
            }



            return map(ts, firstItem.getDelay(), (isSnapshot ? EXU.TYPE.OB_SNAPSHOT : EXU.TYPE.OBCHANGE), pSequence, 0, obcs);

        } 
         
        public static List<EXU> map(DateTimeOffset pTS, long pDelay, EXU.TYPE pType, long pSequence, long pAssetID, OBCS pOBCS)
        {
             
            var result = new List<EXU>();

            if (pType == EXU.TYPE.OB_SNAPSHOT && (pOBCS.asks == null || pOBCS.bids == null || pOBCS.asks.Length < Settings.MINIMUM_ORDERBOOK_ENTIRES_PER_SIDE || pOBCS.bids.Count() < Settings.MINIMUM_ORDERBOOK_ENTIRES_PER_SIDE))
                {
                //Log.console("OBCS SIZE ANOMALY: ASK[" + pOBCS.asks.Count() + "]".PadRight(10) + "BID[" + pOBCS.bids.Count() + "]".PadRight(10) + " @ " + pTS.ms().PadRight(20) + pSequence);
                return result;
            }

            if (OPTIMIZE_OB_CHANGES && pType == EXU.TYPE.OB_SNAPSHOT == false && pOBCS.asks.Length <= 1 && pOBCS.bids.Length <= 1)
            {
                result.Add(new EXU()
                {
                    delay = pDelay,
                    datetime = pTS,
                    type = pType,
                    asset = pAssetID,
                    id = pSequence++,
                    askPrice = pOBCS.asks.Length > 0 ? pOBCS.asks.First().price : double.NaN,
                    askSize = pOBCS.asks.Length > 0 ? pOBCS.asks.First().size : double.NaN,
                    bidPrice = pOBCS.bids.Length > 0 ? pOBCS.bids.First().price : double.NaN,
                    bidSize = pOBCS.bids.Length > 0 ? pOBCS.bids.First().size : double.NaN,
                });
                output += pOBCS.asks.Length + pOBCS.bids.Length; 
            }
            else
            {

                result.Add(new EXU()
                {
                    delay = pDelay,
                    datetime = pTS,
                    type = pType,
                    asset = pAssetID,
                    id = pSequence++,
                    asks = pOBCS.asks.Select(x => (x.price, x.size)).ToArray(),
                    bids = pOBCS.bids.Select(x => (x.price, x.size)).ToArray(),
                });

                output+=result.Last().asks.Count()+result.Last().bids.Count();

                if (result.Last().type == EXU.TYPE.OB_SNAPSHOT && (result.Last().asks == null || result.Last().bids == null))
                {
                    Log.error("OBTOOLS", "Snapshot with null asks or bids at ("+(pSequence-1)+")");
                    return null;
                }
            }

            return result;
        }         */
    }
}
