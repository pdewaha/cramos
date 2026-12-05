using CryptoExchange.Net;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualBasic;
using Newtonsoft.Json;
using NumSharp;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using static Plotly.NET.StyleParam.LinearAxisId;

namespace Cramos
{
    public partial class Instrument
    {
        private const double MAX_DEVIATION_PCT = 0.75;
        public enum LENSE
        {
            FLOW =0,
            MICRO = 1,
            TACTICAL = 2,
            MACRO = 3,
            DAILY = 4,
        };

        public long id;
        public bool blocked;
        public string symbol = "";
        public double price;
        public EXU last;
        public double mutliplier = 12500;
        public double dailynotionalvalue = 1021875000; //M6E harcoded
        public EXU.InstrumentClass instrumentClass;
         
        [Newtonsoft.Json.JsonIgnore]
        public IOrderBook orderbook; 

        // BARS & FLOW -----------------------------------------------
        public Metrics metrics;

        public Bars micro;
        public Bars tactical;
        public Bars macro;
        public Bars daily;

        public DateTimeOffset expiration;

        private IEnumerable<Bar>[] walkers;


        public Instrument(long pID)
        { 
            this.id = pID;
            this.Reset();
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ingestUpdate(Asset pAsset, EXU pEXU, bool pUpdateCandles)
        {
            if (this.id== 42022992)
            {
                var h = true;
                var b = this.orderbook.isValid;
            }


            /// Instrument definition -----------------------------------------------
            if (this.blocked)
                return true;

            if (pEXU.type == EXU.TYPE.DEFINITIONS)
            {

                if (this.symbol == null || this.symbol.Length == 0)
                {
                    this.symbol = pEXU.RawSymbol;
                    this.expiration = pEXU.ExpirationTime;
                }

                this.instrumentClass = pEXU.instrumentClass;

                if (pEXU.instrumentClass == EXU.InstrumentClass.FutureSpread)
                {
                    Log.info("INSTRUMENT", "Received FutureSpread package, blocked instrument ("+this.id+") with sym ("+this.symbol+")"); 

                    this.blocked = true;
                    return true;
                }

            }

            /// STATUS --------------------------------------------------------------
            if (pEXU.type == EXU.TYPE.STATUS)
            {

                //return true;
            }


            /// -----------------------------------------------------------------

            if (pEXU.id != 0 && pEXU.IsBadTsRecv() == false && pEXU.type!=EXU.TYPE.STATUS)
            {
                this.last = pEXU;       
            }

            if (pEXU.type == EXU.TYPE.MOB || pEXU.type == EXU.TYPE.MBP1)
            {
                if (pEXU.instrument == 42022992)
                {
                    var h = true;
                }
                this.orderbook.Absorb(pEXU);                                    
            }

            if (this.price!=0 && pEXU.isTrade && (Math.Abs(pEXU.price - this.price) / this.price) > MAX_DEVIATION_PCT)
            {
                Log.warning("INSTRUMENT", "Received outlier price ("+pEXU.price+") vs real ("+this.price+ ") with sym (" + this.symbol + ")");
                return true;
            }
                

            if (pEXU.isTrade)
                this.price = pEXU.price;

            /// ------------------------------------------------------------------


            if (pEXU.IsSnapshot() == false && pEXU.IsBadTsRecv() == false)
            {
                var set = this.metrics.GetForType(pEXU.type);   
                for (int i = 0; i < set.Length; i++)
                {

                    var res = set[i].receiveFeed(pAsset, this, pEXU);

                    if (res.HasValue)
                    {
                        /*
                        if (set[i].id == MicroMetric.ID.TRADEDELAY && pEXU.isTrade)
                        {
                            var g = true;
                        }*/

                        this.micro.pushMetric(set[i].id, res.Value);
                        this.tactical.pushMetric(set[i].id, res.Value);
                        this.macro.pushMetric(set[i].id, res.Value);
                        this.daily.pushMetric(set[i].id, res.Value);


                    }

                }

                if (pEXU.isTrade && pUpdateCandles) // Needed?
                {
                    this.micro.ingestUpdate(pAsset, this, pEXU);
                    this.tactical.ingestUpdate(pAsset, this, pEXU);
                    this.macro.ingestUpdate(pAsset, this, pEXU);
                    this.daily.ingestUpdate(pAsset, this, pEXU);
                }
            }

            return true;
        }
        
        public void wakeup()
        {
            this.metrics.wakeup();
        }

        public void Reset()
        {
            this.orderbook = Settings.OrderBookModus == Settings.OB_MODE.MBP1 ? new QuoteOrderBook() : new FastLimitOrderBook();
            this.metrics = new Metrics();

            double macroThreshold = this.dailynotionalvalue / 400d;

            double tacticalThreshold = this.dailynotionalvalue / 40000d;

            double microThreshold = this.dailynotionalvalue / 400000d;

            this.micro = new Bars(new Bars.DollarStrategy(microThreshold, this.mutliplier));

            this.tactical = new Bars(new Bars.DollarStrategy(tacticalThreshold, this.mutliplier)); 

            this.macro = new Bars(new Bars.DollarStrategy(macroThreshold, this.mutliplier));

            this.daily = new Bars(new Bars.TimeStrategy(86400)); 

        }

        public void check()
        {
            Log.console("-- SYMBOL (" + this.symbol + ") - " + this.id + " ------");
            Log.console(".Metrics.obdelay.Mean " + this.metrics.get(MicroMetric.ID.OBDELAY).stat100.Mean + " with buffercount " + this.metrics.get(MicroMetric.ID.OBDELAY).Count);
            Log.console("\n.Micro.Head.obdelay.Skip");


            if (this.micro.Count() > 1)
            {
                Log.console(this.micro.get(1).ToString());
                Log.console(this.micro.get(1).get(MicroMetric.ID.OBDELAY).ToString());
            }

            Log.console("\n.Tactical.Head.obdelay.Skip ");

            if (this.tactical.Count() > 1)
            { 
                Log.console(this.tactical.get(1).ToString());
                Log.console(this.tactical.get(1).get(MicroMetric.ID.OBDELAY).ToString());
                Log.console("\n.Macro.Head.obdelay.Skip ");
            }
            if (this.macro.Count() > 1)
            {
                Log.console(this.macro.get(1).ToString());
                Log.console(this.macro.get(1).get(MicroMetric.ID.OBDELAY).ToString());
            }

        }

        public bool checkForCompleteness(bool pCheckSocialToo = true, bool pStrictMode = true)
        {

       /*    if (this.asset.getType() == Asset.TYPE.FUTURE)
            {
            }
       */
             
            return true;
        }

        public void dump()
        {
            Log.console("#################################################################");

            this.daily.dump("DUMP of instrument " + this.symbol + " [" + this.id + "]");
        }
        


        [MethodImpl(MethodImplOptions.AggressiveInlining)]

        public IEnumerable<Bar> candlesIt(Instrument.LENSE pL, bool pSkipFirst = true) => this.walkers[(int)pL];


        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        //public MicroMetric metric(Features.Computed pMetric) => this.metrics.get(pMetric);


        [MethodImpl(MethodImplOptions.AggressiveInlining)]

        /*
        public IEnumerable<double> metrics(Features.Computed pMetric, int pLengthInSec)
        {
            var threshold = Cramos.Now().AddSeconds(-Math.Abs(pLengthInSec));

            return asset.history.metrics.get(pMetric).Where(x => x.ts >= threshold).Select(static x => x.sample);
        }*/

        public IEnumerable<double> metricIt(MicroMetric.ID pMetric, int pLengthInSec)
        {
            // 1. Get current time in nanos
            long nowNanos = Cramos.Now().ToNanos();

            // 2. Calculate threshold: Current Nanos - (Seconds * 1,000,000,000)
            // Using 1L ensures the multiplication happens in long space
            long threshold = nowNanos - (Math.Abs((long)pLengthInSec) * 1_000_000_000L);

            // 3. Compare long vs long (extremely fast)
            //return this.metrics.get(pMetric).Where(x => x.ts >= threshold).Select(static x => x.sample);
            throw new Exception("NOT IMPLement metricIt");
            return null;
        }
    }
}
