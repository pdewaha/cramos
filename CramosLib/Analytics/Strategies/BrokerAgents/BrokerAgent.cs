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
        //protected Dictionary<string, ExchangeOrder> orders;

        protected SemaphoreSlim executionSemaphore => this.semaphoreFor(this.asset.id);

        public bool isBusy => this.hasOpenOrders() || executionSemaphore.CurrentCount == 0;// || this.isInCorruptionPeriod();
        public bool hasOpenOrders() => this.broker.hasOpenOrders(this.asset);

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
            this.queue = new List<Func<Task>>();
            this.semaphores = new ConcurrentDictionary<long, SemaphoreSlim>();
        }
         

        

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void clean()
        {

            if (this.isBusy == false)
            {
                //Log.console("Cleaning queue");
                this.queue.Clear();
            }
        }
         

        public void openNow(ExchangeOrder.SIDE pSide, decimal pSize, string pLabel = "BUYNOW", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pTP = null, decimal? pSL = null)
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

            var f = () => this.broker.placeOrder(this.asset, pSide, ExchangeOrder.DIRECTION.OPEN, ExchangeOrder.TYPE.MARKET, null, null, pSize, pOptions, tpPrice, slPrice);//.ContinueWith(x => this.wrapOrder(pLabel, x.Result));

            //Log.console("Add Placeorder to queue");
            this.queue.Add(f);            
        }

        public void openAt(ExchangeOrder.SIDE pSide, decimal pPrice, decimal pSize, string pLabel = "BUYAT", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pTP = null, decimal? pSL = null)
        {
            var tpPrice = this.ticksToPrice(pTP.sign(), pPrice, pTP);
            var slPrice = this.ticksToPrice(pSL.sign(), pPrice, pSL);
#if !RELEASE
            Log.client("###### EX<<<<<<<C Ordering BUY at (" + pPrice+") (" + pLabel + ") at size (" + pSize + ") for (" + this.asset.fqsymbol + "), current client price of asset (" + this.asset.price + ") ######");
#endif
            var f = () => this.broker.placeOrder(this.asset, pSide, ExchangeOrder.DIRECTION.OPEN, ExchangeOrder.TYPE.LIMIT, pPrice, null, pSize, pOptions, tpPrice, slPrice);//.ContinueWith(x => this.wrapOrder(pLabel, x.Result));

            this.queue.Add(f);
        }

        public void closeNow(ExchangeOrder.SIDE pSide, decimal pSize, string pLabel = "SELLNOW", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pTP = null, decimal? pSL = null)
        {
            var tpPrice = this.ticksToPrice(pTP.sign(), (decimal)this.asset.price, pTP);
            var slPrice = this.ticksToPrice(pSL.sign(), (decimal)this.asset.price, pSL);
#if !RELEASE
            Log.client("###### EX<<<<<<<C Ordering SELL NOW (" + pLabel + ") at size (" + pSize + ") for (" + this.asset.fqsymbol + "), current client price of asset (" + this.asset.price + ") ######");
#endif

            var f = () => this.broker.placeOrder(this.asset, pSide, ExchangeOrder.DIRECTION.CLOSE, ExchangeOrder.TYPE.MARKET, null, null, pSize, pOptions, tpPrice, slPrice);//.ContinueWith(x => this.wrapOrder(pLabel, x.Result));

            this.queue.Add(f);
        }

        public void closeAt(ExchangeOrder.SIDE pSide, decimal pPrice, decimal pSize, string pLabel = "SELLAT", ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pTP = null, decimal? pSL = null)
        {
            var tpPrice = this.ticksToPrice(pTP.sign(), pPrice, pTP);
            var slPrice = this.ticksToPrice(pSL.sign(), pPrice, pSL);

#if !RELEASE
            Log.client("###### EX<<<<<<<C Ordering SELL at (" + pPrice + ") (" + pLabel + ") at size (" + pSize + ") for (" + this.asset.fqsymbol + "), current client price of asset (" + this.asset.price + ") ######");
#endif
            var f = () => this.broker.placeOrder(this.asset, pSide, ExchangeOrder.DIRECTION.CLOSE, ExchangeOrder.TYPE.LIMIT, pPrice, null, pSize, pOptions, tpPrice, slPrice);//.ContinueWith(x => this.wrapOrder(pLabel, x.Result));

            this.queue.Add(f);
        }

        private decimal? ticksToPrice(decimal pDirection, decimal pPrice, decimal? pTicks)
        {
            if (pTicks.HasValue == false)
                return null;

           // var directionFactor = 1 * (pDirection==ExchangeOrder.DIRECTION.LONG ? 1 : -1);

            return (Math.Abs(pTicks.Value) * pDirection * asset.quoteprecision)+pPrice;
        }

        public void reset()
        {
#if !RELEASE
            Log.client("###### EX<<<<<<<C Resetting (" + this.asset.fqsymbol + ") ######");
#endif
            var f = () => this.broker.resetAsset(this.asset);

            this.queue.Add(f);
        }

        public bool isInCorruptionPeriod()
        {
            return this.lastCorruption.HasValue && (Cramos.Now() - this.lastCorruption.Value).TotalSeconds < Settings.ORDER_CORRUPTION_COOLOFF;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool execute()
        {

            
            if (this.isBusy)
                return false;

            //Log.console("Checking queue count, aftr busy");
            if (this.queue.Count == 0)
                return true;

#if !RELEASE
            Log.client("Executing order posting in background for (" + this.queue.Count + ") with semaphores free ("+this.executionSemaphore.CurrentCount+")");
#endif
            try
            {
                this.executionSemaphore.Wait();
              
                try
                {

                    //Log.console("Iterating queue");
                    foreach (var item in this.queue)
                        item();

                    //Log.console("Checking multiple executions");
                    if (this.queue.Count() > 1)
                        throw new Exception("Multiple parallel executions not supported");

                   //Log.console("CLearing queue in broker agent loop");
                    this.queue.Clear();
                    /*
                    var Q = this.queue.Select(x => x()).ToArray();
                    
                    await Task.WhenAll(Q);       
              */
                }
                finally
                {
                    this.executionSemaphore.Release();
#if !RELEASE
                    Log.client("BrokerAgent queue execution thread finished (id: " + (counter++) + ")### with last corruption (" + (this.lastCorruption.HasValue ? this.lastCorruption.Value.ms() : "EMPTY") + ")");
#endif
                } 
               
#if !RELEASE
                Log.client("Broker agent freed, continuing execution with timeline");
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

        public virtual bool receiveUpdate(iUpdate pUpdate)
        {
            try
            {
           
                if (pUpdate.asset.HasValue==false || pUpdate.asset != this.asset.id)
                    return false;             

            } catch (Exception e)
            {
                Log.error("BROKERAGENT", "Exception during reception ("+e.Message+")");
            }

            return true;            
        }

        public bool cancelAll()
        {
            Log.client("###### EX<<<<<<<C Cancelling All");

            this.queue.Add(() => this.broker.cancelOrdersFor(this.asset));

            return true;
        }
         
        /*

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
                    /*

                  async public void modify(string pLabel, ExchangeOrder pOrder, decimal? pLimitOrTrailingStop, decimal? pSize) 
                  {
                      var f = () => this.broker.modifyOrder(pOrder, pLimitOrTrailingStop, pSize).ContinueWith(x => this.wrapOrder(pLabel, x.Result));
                      this.queue.Add(f);
                  }
                  */

                }
}
