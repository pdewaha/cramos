using Cramos;
using MathNet.Numerics;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualBasic;
using SharpLearning.Containers;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.Intrinsics.Arm;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static Cramos.Commands.test;
using static Cramos.IPrediction;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static TorchSharp.torch.utils;

namespace Cramos
{
    public class ExchangeSimulator
    {

        private List<PNL> pnls;

        public static ExchangeSimulator instance { get; set; }

        private class pad
        {
            public Asset asset;
            public HedgedPosition _long;
            public HedgedPosition _short;
            public decimal price;
  
        }


        private long clockSkews;
        private SimExchange exchange;

        private long latency;
        public PriorityQueue<(DateTimeOffset timing, Action action, string type), (DateTimeOffset, long)> q;

        private bool clockSetControl;
        private long seq;
        private long ordersQueued;

        public bool haveOpenOrdersFor(Asset pA) => this.exchange.hasOpenOrders(pA);
        public bool isBusy => this.ordersQueued > 0;

        private ISimulatable model;

        private Dictionary<long, pad> assets;
        private Action<double> progressCB;
        public bool fastMode; 

        public DateTimeOffset clock;
        public string clockReason;
        private DateTimeOffset? lastClock;
        public SynthesisReport report;
        private Run run;

        DateTimeOffset? last;
 
        public ExchangeSimulator(Run pRun, ISimulatable pModel)
        {
            /*if (pEnableLogBook)
                LogBook.Enable();*/

            instance = this;
            this.run = pRun;
            this.assets = new Dictionary<long, pad>();
            this.model = pModel;            
            this.exchange = new SimExchange(Cramos.get(), this.rawReceiver);
            //this.ds = pDS;                        
            this.q = new PriorityQueue<(DateTimeOffset timing, Action action, string type), (DateTimeOffset, long)>();

            this.pnls = new List<PNL>();
            Cramos.get().mod<Storage>().delete("log", "tracking.txt");
            //LogBook.Enable();
        }


        //public bool havePosition(Asset pA) => pA.position.havePositionthis.assets[pA.id].asset.position._long.havePosition || this.assets[pA.id].asset.position._short.havePosition;
        


        public bool digest(ref DataPoint dp)
        {

            if (this.last.HasValue && dp.servertime.Day != this.last.Value.Day)
            {
                //Log.file("pnl.txt", "Day " +this.last+" counter "+counter+" pnl on day "+pnl.R(4)+" Total pnl ("+ this.results.pnl.R(4) + ")");                
               // this.pnl = this.results.pnl- this.pnl;
            }

            this.last = dp.servertime;



            //            this.write(dp.servertime.ms() + " Price: " + dp.price + " score (" + dp.prediction + ") certainty (" + dp.certainty + ") " /*+ string.Join(",'", dp.Features ?? new double[0])*/);
            
            this.latency = dp.delay;
            
            //Log.console("Latency now " + this.latency);


            if (this.assets.ContainsKey(dp.asset) == false)
            {
                var a = Cramos.get().getAssets().get(dp.asset);
                this.assets.Add(dp.asset, new pad() { 
                    asset = a, 
                    _long = new HedgedPosition(ExchangeOrder.SIDE.LONG, a),
                    _short = new HedgedPosition(ExchangeOrder.SIDE.SHORT, a),                   
                });
            }  

            var pad = this.assets[dp.asset];
            var asset = pad.asset;
            var stime = dp.servertime;

         
            // tradeupdate, decision, orders, orderupdates
            this.emptyQ(stime);

            //  Log.debug("SIM", "Dequeued on server trade @ "+stime.ms());

            this.setClock(stime, "Trade Update @ servertime " + stime.ms() + " vs client arrival " + dp.ts.ms());

            this.exchange.setPrice(dp.asset, (decimal)dp.price, stime);

            this.exchange.evaluateOrders(asset);

            DataPoint dpp = dp;

            var action = () =>
            {
                this.evaluateClientSide(asset, dpp);
            };

     
            this.q.Enqueue((dp.ts, action, "ClientSideTradeUpdate [" + dp.price + "]"), (dp.ts, seq++));

            return true;
        }

        public void wrapup()
        {
            
            var analyser = new PerformanceAnalyser();
                        
            this.report = analyser.analyze(this.run, this.pnls);
        }

        public void restore()
        {
            foreach (var item in this.assets.Values) 
            {
                item.asset.position._long.takeFrom(item._long);
                item.asset.position._short.takeFrom(item._short);
            }
        }

        public void backup()
        {
            foreach (var item in this.assets.Values)
            {
                item._long.takeFrom(item.asset.position._long);
                item._short.takeFrom(item.asset.position._short);
            }
        }

        private void evaluateClientSide(Asset pAsset, DataPoint dp)
        {

            //  Log.console("EVAL CLIENT " + dp.price + " " + this.clock+" PRED "+dp.prediction);
            LogBook.entry.price = dp.price;

            var pad = this.assets[dp.asset];

            pad.asset.instrumentMng.ActiveInstrument.price = dp.price;
            pad.asset.position._long.trackPrice((decimal)dp.price);
            pad.asset.position._short.trackPrice((decimal)dp.price); 

            LogBook.entry.prediction = dp.label.prediction;
            LogBook.entry.probability = dp.label.certainty;

            if (double.IsNaN(dp.label.prediction) == false && double.IsNaN(dp.label.certainty) == false)
            {
//                pAsset.history.price = pad.price;
                this.model.decide(pAsset, dp.label.prediction, dp.label.certainty, this);
            }
        }

        // Clock is client perspective
        // Then this is wrong, EXU = localtime already.
        // enqueuing actions needs to add latency 
        private void setClock(DateTimeOffset pT, string pExp, long? pLatency = null)
        {
            // Log.debug("SIM", "Requested ["+pT.ms()+"] for "+pExp);

            if (clockSetControl && pT < this.clock)
            {
                //   Log.debug("SIM", "Synchronicity problem Current: [" + this.clock.ms() + "] vs [" + pT.ms() + "] [" + pExp + "] requested");
                this.clockSkews++;
                return;
            }

            this.clock = pT;
            this.clockReason = pExp;

            Cramos.get().clock.setVirtualClockTo(pT, pExp, false);

            this.clockSetControl = true;

             
        }

        private void emptyQ(DateTimeOffset pLimit)
        {
            while (this.q.Count > 0 && this.q.Peek().timing < pLimit)
            {
                var item = this.q.Dequeue();
                 
                this.setClock(item.timing, item.type + " @ " + item.timing.ms());

                item.action();
            }
        }

        public decimal? ticksToPrice(Asset pA, decimal pDirection, decimal pPrice, decimal? pTicks)
        {
            if (pTicks.HasValue == false)
                return null;
              
            return (Math.Abs(pTicks.Value) * pDirection * pA.quoteprecision) + pPrice; // quote = $
        }

        public void enterLimitPosition(Asset pA, decimal pPriceTicks, double pSize, double pTP, double pSL)
        {

            var tp = this.ticksToPrice(pA, (decimal)pTP.sign(), (decimal)pA.price, (decimal)pTP);
            var sl = this.ticksToPrice(pA, (decimal)pSL.sign(), (decimal)pA.price, (decimal)pSL);
            var price = this.ticksToPrice(pA, pPriceTicks.sign(), (decimal)pA.price, (decimal)pPriceTicks);

            LogBook.entry.clientorder = "Limit Long (Price: "+ price + " TP:" + tp + ", SL:" + sl + ")";
         

            Action action = () =>
            {
                Log.console("Now entering lmit " + price);
            
                this.exchange.placeOrderForRaw(this.clock, pA, ExchangeOrder.SIDE.LONG, ExchangeOrder.DIRECTION.OPEN, ExchangeOrder.TYPE.LIMIT, price, (decimal)pSize, null, ExchangeOrder.FLAGS.EMPTY, (decimal)tp, (decimal)sl);
                this.ordersQueued--;
            };

            var timing = this.clock.AddMicroseconds(this.latency);

            this.q.Enqueue((timing, action, "Received Limit Order @Server Long (TP:" + tp + ", SL:" + sl + ") @ " + timing.ms()), (timing, seq++));
            this.ordersQueued++;
        }

        public void enterMarketPosition(Asset pA, double pSize, double pTP, double pSL)
        {
             
            var tp = this.ticksToPrice(pA, (decimal)pTP.sign(), (decimal)pA.price, (decimal)pTP);
            var sl = this.ticksToPrice(pA, (decimal)pSL.sign(), (decimal)pA.price, (decimal)pSL);

            LogBook.entry.clientorder = "Market Long (TP:" + tp + ", SL:" + sl + ")";

            //Log.console("Long market (client price: "+pA.price+") (TP:" + tp + ", SL:" + sl + ") current size " + pA.position.positionSize);

            Action action = () =>
            {
                this.exchange.placeOrderForRaw(this.clock, pA, ExchangeOrder.SIDE.LONG, ExchangeOrder.DIRECTION.OPEN, ExchangeOrder.TYPE.MARKET, null, (decimal)pSize, null, ExchangeOrder.FLAGS.EMPTY, (decimal)tp, (decimal)sl);
                this.ordersQueued--;
            }; 

            var timing = this.clock.AddMicroseconds(this.latency);

            this.q.Enqueue((timing, action, "Received Market Order @Server Long (TP:" + tp + ", SL:" + sl + ") @ " + timing.ms()), (timing, seq++));
            this.ordersQueued++;
        }

        public void rawReceiver(iUpdate pU)
        { 

            Action action = () => this.work(pU as OrderUpdate);

            if (pU is OrderUpdate)
            {
                var target = this.clock.AddMicroseconds(this.latency);

                //Log.console("Raw Received update " + pU+" @ "+target.ms()+" "+seq+" using latency "+this.latency);

                if (this.lastClock.HasValue && target < this.lastClock) 
                {
                    //Log.console("Readjusting clock before orderupdate enq");
                    target = this.lastClock.Value;
                }

                this.lastClock = target;
                this.q.Enqueue((target, action, "OrderUpdate received on client [" + pU + "]"), (target, seq++));
            }
        }

        public void work(OrderUpdate pU)
        {
             
            if (pU.state != ExchangeOrder.STATE.PARTIALLYFILLED && pU.state != ExchangeOrder.STATE.FILLED)
                return;
 

            var pad = this.assets[pU.asset.Value];
            var position = pad.asset.position.getPositionForSide(pU.side);
            var positionPrice = position.price;
            var drawdown = position.maxdrawdown;
            var cost = position.getCost();

            //Log.console("Update: " + pU);

            position.adjustPositions(pU);

            //pad.result.fees += pU.fees;

            if (pU.fees > 0)
                LogBook.entry.fees = (double)pU.fees;

            if (pU.order.isReducing() == false)
            {
                LogBook.entry.clientorder = "Accounted open at [" + pU.averageprice + "] size [" + pU.filledsize + "]";
                //Log.console("Opened at " + pU.averageprice);
            }

            if (pU.order.isReducing())
            {

                var filledSize = pU.filledsize;
                var avgPrice = pU.averageprice;
                var sideModul = pU.side == ExchangeOrder.SIDE.LONG ? 1m : -1m;
                var gain = (decimal)((avgPrice.Value - positionPrice) * sideModul);
                var again = (gain * filledSize.Value);
 
                LogBook.entry.pnl = (double) again;
                LogBook.entry.clientorder = "Accounted close with gain [" + again + "]";
                                 
                var pnl = new PNL(Cramos.get().getRunID(), pad.asset)
                {
                    created = this.clock,
                    side = (int) pU.side,
                    size = filledSize.Value,
                    price = avgPrice.Value,
                    leverage = 1,
                    fees = pU.fees,
                    pnl = again,
                    unrealized = position.size > 0 ? position.getUnrealised(pU.price) : 0,
                    wrapup = position.size == 0,
                    maxcost = cost,
                    maxdrawdown = drawdown,
                    
                };

                this.pnls.Add(pnl);
            }


        }
    }
}
