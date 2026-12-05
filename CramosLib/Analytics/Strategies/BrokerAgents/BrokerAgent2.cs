using NumSharp;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;
using static Cramos.SimExchange;
using static Plotly.NET.StyleParam.ColorComponentBound;
using static System.Net.WebRequestMethods;

namespace Cramos
{
    abstract public class BrokerAgent: IReceivable
    {
        public static bool synchroneousMode = true;

        private static int counter;
        public static SemaphoreSlim executioners = new SemaphoreSlim(9999);
        protected UniqueAssetStrategy strategy;
        //protected Params parameters => this.strategy.parms;
        protected Asset asset => this.strategy.asset;
        protected Broker broker => Cramos.get().mod<Broker>();
       // protected Position position=>this.asset.position;
        protected Dictionary<string, ExchangeOrder> orders;

        protected SemaphoreSlim executionSemaphore => this.semaphoreFor(this.asset.id);
        public bool isBusy => executionSemaphore.CurrentCount == 0 || this.isInCorruptionPeriod();

        private ConcurrentDictionary<long, SemaphoreSlim> semaphores;

        private List<Func<Task>> queue;
        private DateTimeOffset? lastCorruption;



        public SemaphoreSlim semaphoreFor(long pAssetID)
        {
            if (this.semaphores.ContainsKey(pAssetID) == false)
                this.semaphores.TryAdd(pAssetID, new SemaphoreSlim(1));

            return this.semaphores[pAssetID];
        }

        public BrokerAgent()
        {
            this.orders = new Dictionary<string, ExchangeOrder>();
            this.queue = new List<Func<Task>>();
            this.semaphores = new ConcurrentDictionary<long, SemaphoreSlim>();
        }

        public static int getExecutionerCount()
        {
            return 9999-BrokerAgent.executioners.CurrentCount;
        }
       
        public bool hasOpenOrders()
        {
            return this.broker.hasOpenOrders(this.asset);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void clean()
        {
            this.queue.Clear();
        }

        public void wipe()
        {
            this.queue.Clear();
            this.orders.Clear();
        }


        private void wrapOrder(string pLabel, ExchangeOrder pOrder)
        {
            if (pOrder != null)
                this.orders[pLabel] = pOrder;
            else {
                Counters.get().OrderAnomalies++;
                Log.client("For asset (" + this.asset.getFQSymbol() + "), couldn't execute order (" + pLabel + ")");
                this.lastCorruption = Cramos.Now();
            }
        } 

        public void buyNow(decimal pSize, string pLabel = "BUYNOW", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pTP = null, decimal? pSL = null)
        {
            var tpPrice = this.ticksToPrice(pTP.sign(), (decimal)this.asset.price, pTP);
            var slPrice = this.ticksToPrice(pSL.sign(), (decimal)this.asset.price, pSL);

#if !RELEASE
            Log.client("###### EX<<<<<<<C Ordering BUY NOW (" + pLabel + ") at size (" + pSize + ") for (" + this.asset.fqsymbol + "), current client price of asset (" + this.asset.price + ") ######");

            if (tpPrice.HasValue)
                Log.client("###### EX<<<<<<<C Immediate TP set to ("+tpPrice.Value.R(6)+") ######");

            if (slPrice.HasValue)
                Log.client("###### EX<<<<<<<C Immediate SL set to (" + slPrice.Value.R(6) + ") ######");
#endif

            var f  = () => this.broker.placeOrder(this.asset, ExchangeOrder.DIRECTION.BUY, ExchangeOrder.TYPE.MARKET, null, null, pSize, pOptions, tpPrice, slPrice).ContinueWith(x => this.wrapOrder(pLabel, x.Result));

            this.queue.Add(f);
            
        }

        public void buyAt(decimal pPrice, decimal pSize, string pLabel = "BUYAT", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pTP = null, decimal? pSL = null)
        {
            var tpPrice = this.ticksToPrice(pTP.sign(), pPrice, pTP);
            var slPrice = this.ticksToPrice(pSL.sign(), pPrice, pSL);
#if !RELEASE
            Log.client("###### EX<<<<<<<C Ordering BUY at (" + pPrice+") (" + pLabel + ") at size (" + pSize + ") for (" + this.asset.fqsymbol + "), current client price of asset (" + this.asset.price + ") ######");
#endif
            var f = () => this.broker.placeOrder(this.asset, ExchangeOrder.DIRECTION.BUY, ExchangeOrder.TYPE.LIMIT, pPrice, null, pSize, pOptions, tpPrice, slPrice).ContinueWith(x => this.wrapOrder(pLabel, x.Result));

            this.queue.Add(f);
        }

        public void sellNow(decimal pSize, string pLabel = "SELLNOW", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pTP = null, decimal? pSL = null)
        {
            var tpPrice = this.ticksToPrice(pTP.sign(), (decimal)this.asset.price, pTP);
            var slPrice = this.ticksToPrice(pSL.sign(), (decimal)this.asset.price, pSL);
#if !RELEASE
            Log.client("###### EX<<<<<<<C Ordering SELL NOW (" + pLabel + ") at size (" + pSize + ") for (" + this.asset.fqsymbol + "), current client price of asset (" + this.asset.price + ") ######");
#endif

            var f = () => this.broker.placeOrder(this.asset, ExchangeOrder.DIRECTION.SELL, ExchangeOrder.TYPE.MARKET, null, null, pSize, pOptions, tpPrice, slPrice).ContinueWith(x => this.wrapOrder(pLabel, x.Result));

            this.queue.Add(f);
        }

        public void sellAt(decimal pPrice, decimal pSize, string pLabel = "SELLAT", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pTP = null, decimal? pSL = null)
        {
            var tpPrice = this.ticksToPrice(pTP.sign(), pPrice, pTP);
            var slPrice = this.ticksToPrice(pSL.sign(), pPrice, pSL);

#if !RELEASE
            Log.client("###### EX<<<<<<<C Ordering SELL at (" + pPrice + ") (" + pLabel + ") at size (" + pSize + ") for (" + this.asset.fqsymbol + "), current client price of asset (" + this.asset.price + ") ######");
#endif
            var f = () => this.broker.placeOrder(this.asset, ExchangeOrder.DIRECTION.SELL, ExchangeOrder.TYPE.LIMIT, pPrice, null, pSize, pOptions, tpPrice, slPrice).ContinueWith(x => this.wrapOrder(pLabel, x.Result));

            this.queue.Add(f);
        }

        private decimal? ticksToPrice(decimal pDirection, decimal pPrice, decimal? pTicks)
        {
            if (pTicks.HasValue == false)
                return null;

           // var directionFactor = 1 * (pDirection==ExchangeOrder.DIRECTION.LONG ? 1 : -1);

            return (Math.Abs(pTicks.Value) * pDirection * asset.quoteprecision)+pPrice;
        }/*

        // FTX cannot specify trigger price with moving stop loss
        public void movingstoploss(decimal pTicks, decimal pSize, string pLabel="MSL", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.REDUCE_ONLY)
        {

            var directionFactor = this.asset.position.isLong ? -1 : 1;
#if !RELEASE
            Log.client("###### EX<<<<<<<C Ordering moving stop loss with (" + pTicks + ") ticks,  (" + pLabel + ") at size (" + pSize + ") for (" + this.asset.fqsymbol + "), current client price of asset (" + this.asset.price + ") ######");
#endif

            var f = () => this.broker.placeOrder(this.asset, (this.asset.position.isLong ? ExchangeOrder.DIRECTION.SHORT : ExchangeOrder.DIRECTION.LONG), ExchangeOrder.TYPE.MOVING_STOPLOSS, null, pTicks, pSize, pOptions | ExchangeOrder.FLAGS.REDUCE_ONLY).ContinueWith(x => this.wrapOrder(pLabel, x.Result));
            this.queue.Add(f);
        }
        

        public void takeprofit(decimal pTicks, decimal pSize,  string pLabel ="TP", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.REDUCE_ONLY)
        {
            var tpPrice =  this.ticksToPrice(this.asset.position.isLong ? 1 : -1, asset.position.entryprice, pTicks); // (pTicks * directionFactor * asset.priceresolution)

#if !RELEASE
            Log.client("###### EX<<<<<<<C Ordering take profit with (" + pTicks + ") ticks,  (" + pLabel + ") at size (" + pSize + ") for (" + this.asset.fqsymbol + "), current client price of asset(" + this.asset.price+ ") vs position entry (" + asset.position.entryprice + ") ######");
#endif

            var f = () => this.broker.placeOrder(this.asset, (this.asset.position.isLong ? ExchangeOrder.DIRECTION.SHORT : ExchangeOrder.DIRECTION.LONG), ExchangeOrder.TYPE.TAKEPROFIT, tpPrice, null, pSize, pOptions | ExchangeOrder.FLAGS.REDUCE_ONLY).ContinueWith(x => this.wrapOrder(pLabel, x.Result));

            this.queue.Add(f);
        }

        public void stoploss(decimal pTicks, decimal pSize,  string pLabel ="SL", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.REDUCE_ONLY)
        {

            var slPrice = this.ticksToPrice(this.asset.position.isLong ? 1 : -1, asset.position.entryprice, pTicks); // (pTicks * directionFactor * asset.priceresolution)
#if !RELEASE
            Log.client("###### EX<<<<<<<C Ordering stoploss with (" + pTicks + ") ticks,  (" + pLabel + ") at size (" + pSize + ") for (" + this.asset.fqsymbol + "), current client price of asset (" + this.asset.price + ") vs position entry ("+asset.position.entryprice + ") ######");
#endif

            var f = () => this.broker.placeOrder(this.asset, (this.asset.position.isLong ? ExchangeOrder.DIRECTION.SHORT : ExchangeOrder.DIRECTION.LONG), ExchangeOrder.TYPE.STOPLOSS, slPrice, null, pSize, pOptions | ExchangeOrder.FLAGS.REDUCE_ONLY).ContinueWith(x => this.wrapOrder(pLabel, x.Result));

            this.queue.Add(f);
        }*/

        public void reset()
        {
#if !RELEASE
            Log.client("###### EX<<<<<<<C Resetting (" + this.asset.fqsymbol + ") ######");
#endif
            var f = () => this.broker.resetAsset(this.asset);

            this.queue.Add(f);

        }

        async public void cancel(string pLabel)
        {
#if !RELEASE
            Log.client("###### EX<<<<<<<C Cancelling order (" + pLabel+") ######");
#endif
            if (this.orders.ContainsKey(pLabel) == false || this.orders[pLabel].rid.isEmpty())
                return;

            var f = () => cancelCallback(this.asset, pLabel, this.orders[pLabel].rid);

            this.queue.Add(f);
        }

        async private Task<bool> cancelCallback(Asset pAsset, string pLabel, Guid pRID)
        {
            if (await this.broker.cancelOrder(pAsset, pRID))
            {            
                this.orders.Remove(pLabel);

                filterOrders();

                return true;
            }

            return false;
        }

        private void filterOrders()
        {
             this.orders = this.orders.Where(x => x.Value.isClosed == false).ToDictionary(x => x.Key, x => x.Value);
        }

        public bool cancelAll()
        {
            Log.client("###### EX<<<<<<<C Cancelling All");

            this.queue.Add(()=>this.cancelAllCallback(this.asset));

            return true;
        }

        async private Task<bool> cancelAllCallback(Asset pAsset)
        {
            if (await this.broker.cancelOrdersFor(pAsset))
            {
                this.orders.Clear();
                return true;
            }

            return false;
        }/*

        async public void modify(string pLabel, ExchangeOrder pOrder, decimal? pLimitOrTrailingStop, decimal? pSize) 
        {
            var f = () => this.broker.modifyOrder(pOrder, pLimitOrTrailingStop, pSize).ContinueWith(x => this.wrapOrder(pLabel, x.Result));
            this.queue.Add(f);
        }
        */
        public bool isInCorruptionPeriod()
        {
            return this.lastCorruption.HasValue && (Cramos.Now() - this.lastCorruption.Value).TotalSeconds < Settings.ORDER_CORRUPTION_COOLOFF;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool execute()
        {
            if (this.queue.Count == 0)
                return true;
            
            if (this.isBusy)
                return false;
#if !RELEASE
            Log.debug("BROKERAGENT", "Executing order posting in background for (" + this.queue.Count + ") with semaphores free ("+this.executionSemaphore.CurrentCount+")");
#endif
            try
            {
                this.executionSemaphore.Wait();
                var sync = this.broker.getSynchFor(this.asset.id);
                sync.expect(this.queue.Count);

                Task.Run(async () =>
                {
                    try
                    {
                        var Q = this.queue.Select(x => x().ContinueWith(x=>sync.decrement())).ToArray();
                        this.queue.Clear();
                        await Task.WhenAll(Q);

                        if (this.isInCorruptionPeriod())
                        {
#if !RELEASE
                            Log.client("Order execution error, order state now [" + this.orders.Select(x => x.Key + "=>" + x.Value).limit(1999) + "]");
#endif
                        }                        
                    }
                    finally
                    {
                        this.executionSemaphore.Release();
#if !RELEASE
                        Log.debug("BROKERAGENT", "BrokerAgent queue execution thread finished (id: " + (counter++) + ")### with last corruption (" + (this.lastCorruption.HasValue ? this.lastCorruption.Value.ms() : "EMPTY") + ")");
#endif
                    }
                });

                sync.wait();
#if !RELEASE
                Log.debug("BROKERAGENT", "Broker agent freed, continuing execution with timeline");
#endif
            }
            catch (Exception ex)
            {
                Log.error("BAGENT", "Exception during launch orders ("+ex.Message+")");
            }

  
            return true;
        }

        public void setStrategy(UniqueAssetStrategy pStrategy)
        {
            this.strategy = pStrategy;
        }

        private bool handleOrdersSync(OrdersSynchUpdate pUpdate)
        {
            var rids = pUpdate.orders.Select(x => x.rid);

            var originalCount = this.orders.Where(x=>x.Value.isClosed==false).Count();

            this.orders = this.orders.Where(x => x.Value.rid!=null || rids.Contains(x.Value.rid)).ToDictionary(x=>x.Key, x=>x.Value);


            if (this.orders.Count != originalCount)
            {
                var count = originalCount - this.orders.Count;
                Log.warning("BROKER", "OrdersUpdate syncher filtered ("+(count)+") elements, leaving ("+this.orders.Count+") valids");
                Counters.get().OrderAnomalies += count;
            }

            return true;
        }

        public virtual bool receiveUpdate(iUpdate pUpdate)
        {
            try
            {
                if (pUpdate is OrdersSynchUpdate)
                    return this.handleOrdersSync(pUpdate as OrdersSynchUpdate);       
   
                if (pUpdate.asset.HasValue==false || pUpdate.asset != this.asset.id)
                    return false;             

                if (pUpdate is BrokerUpdate)
                {
                    var order = (pUpdate as BrokerUpdate).order;
                    var label = this.orders.Where(x => x.Value.rid == (pUpdate as BrokerUpdate).rid /*|| (order.hint.HasValue && x.Value.rid == order.hint)*/).Select(x => x.Key).FirstOrDefault();

                    if (label != null)
                    {
                        //Log.debug("BROKERAGENT", "Found with brokeragent label (" + label + ")");

                        var old = this.orders[label];
                        this.orders[label] = order;

#if !RELEASE
                        //            Log.debug("AGENT", "Order (" + label + ") update callback (" + asset.fqsymbol + "), type (" + (old != null ? old.getType().ToString() : "<empty>") + ") old state (" + (old != null ? old.getState().ToString() : "<empty>") + "), new state (" + order.getState() + ")");
#endif
                   //     using (crono.start("OrderUpdatedFlat"))
                            this.orderUpdated(label, old, order);
                    }
                    else
                    {
                        //   using (crono.start("OrderUpdatedHeur"))
                        var match = heuristicTriggerOrderMatch(order);
                        if (match!=null)
                            this.orderUpdated(match, this.orders[match], order);
                        else
                            this.orderUpdated(null, null, order);
                    }

                    this.filterOrders();
                   
                }
            } catch (Exception e)
            {
                Log.error("BROKERAGENT", "Exception during reception ("+e.Message+")");
            }

            return true;            
        }        

        /*
  
        protected Decimal smartRound(Decimal pNumber, int pDirection)
        {
            if (pDirection > 0)
                return Math.Ceiling(pNumber / (Decimal)this.asset.quoteprecision) * (Decimal)this.asset.quoteprecision;

            if (pDirection < 0)
                return Math.Floor(pNumber / (Decimal)this.asset.quoteprecision) * (Decimal)this.asset.quoteprecision;

            return pNumber;
        }*/
    }
}
