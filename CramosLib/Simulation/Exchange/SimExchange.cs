using Cramos.Framework.Simulation.Exchange;
using CryptoExchange.Net;
using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.CommonObjects;
using MathNet.Numerics.Financial;
using Microsoft.VisualBasic;
using Newtonsoft.Json;
using SequentialGuid;
using System;
using System.CodeDom;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Terminal.Gui;
using static Cramos.SimExchange;
using static Slapper.AutoMapper;

namespace Cramos
{
    public class SimExchange
    {
        public const bool DEBUG = false;

        public enum SIDE
        {
            LONG = 1,
            SHORT = -1

        }; 

        public class Prices
        {
            public decimal price;
            public decimal previous;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool crosses(decimal pPrice)
            {
                return (previous <= pPrice && price >= pPrice) || (previous >= pPrice && price <= pPrice);
            }
        }

        public static bool SILENT_FAIL = true;

        private static long orderId;
        public static int idx;
        public bool dirty;
        private Cramos cramos;
        private double leverage;
        public string account => this.cramos.getAccount();
        private Dictionary<Asset, Position> positions;
        private SemaphoreSlim semaphore;
        private SEMatchingEngine mengine;
        public Dictionary<long, Prices> assetPrices;
        private Timeline timeline;
        public DateTimeOffset pricetime;
        private Dictionary<long, (SEAssetPad _long, SEAssetPad _short)> pads;
        private Action<iUpdate> updateReceiver;

        public SimExchange(Cramos pCramos, Action<iUpdate> pUpdateReceiver)
        {
            this.cramos = pCramos;
            this.semaphore = new SemaphoreSlim(1);
            this.positions = new Dictionary<Asset, Position>();
            this.assetPrices = new Dictionary<long, Prices>();
            this.timeline = Cramos.get().getTimeline();
            this.timeline.setExchange(this);
            this.pads = new Dictionary<long, (SEAssetPad _long, SEAssetPad _short)>();
            this.mengine = new SEMatchingEngine(this);

            orderId = 1000000;// Utils.getLongUniqueID();
            this.updateReceiver = pUpdateReceiver;   
        }

        public decimal calculateFeesFor(Asset pA, decimal pPrice, decimal pSize, ExchangeOrder.TYPE pType) => (pType == ExchangeOrder.TYPE.LIMIT ? pA.makerfee : pA.takerfee) * pPrice * pSize;

        private void setPriceFor(long pID, decimal pPrice, DateTimeOffset pPriceTime)
        {

            this.pricetime = pPriceTime;

            if (this.assetPrices.ContainsKey(pID) == false)
                this.assetPrices.TryAdd(pID, new Prices() { price = pPrice });
            else
            {
                this.assetPrices[pID].previous = this.assetPrices[pID].price;
                this.assetPrices[pID].price = pPrice;
            }
        }

        private Prices getPriceFor(Asset pAsset)
        {
            if (this.assetPrices.ContainsKey(pAsset.id) == false)
                this.assetPrices.TryAdd(pAsset.id, new Prices());

            return this.assetPrices[pAsset.id];
        }

        public void setLeverage(double pLeverage)
        {
            this.leverage = pLeverage;
        }

        public void setPrice(long pAssetID, decimal pPrice, DateTimeOffset pPriceTime)
        {
            //if (SEMatchingEngine.co>320)
            // Log.console("Setting price to " + pPrice + " at " + pPriceTime.ms());

            this.setPriceFor(pAssetID, (decimal)pPrice, pPriceTime);
        }


        public static string sms()
        {
            return Cramos.Now().sms(); // clock.Value.sms();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void sendOrderUpdate(OrderUpdate pUpate)
        {
            LogBook.addExchFeedback(pUpate.ToString());
            //Log.console("SENDING EX=>C: " + pUpate.ToString()+" with ID "+ pUpate.rid);

            // here magic
            this.updateReceiver(pUpate);
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool isValidOrder(Asset pAsset, ExchangeOrder pOrder)
        {
            if (pOrder.type != ExchangeOrder.TYPE.MARKET && pOrder.type!= ExchangeOrder.TYPE.LIMIT)
                throw new Exception("ExchangeOrder of type (" + pOrder.type + ") not support by simexchange");

            if (pOrder.price.HasValue == false && pOrder.type != ExchangeOrder.TYPE.MARKET)
                throw new Exception("Order type (" + pOrder.type + ") needs price");

            if (pOrder.hasFlag(ExchangeOrder.FLAGS.REDUCE_ONLY) == false)
                return true;

            var pad = this.getPad(pAsset, pOrder.isLong ? SIDE.LONG : SIDE.SHORT);

            if (pad.size < pOrder.size)
            {
                Log.info("SIMEX", "Non applicable order (" + pOrder.type + ") found, reduce only to big for curren size (" + pad.size + ")");
                return false;
            }

            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        virtual public bool evaluateOrders(Asset pAsset, bool pUseLocking = true)
        {
            try
            {
                if (LogBook.isEnabled())
                {
                    LogBook.entry.exchangeOrderCount = this.getOpenOrdersCount();
                }

                if (pUseLocking)
                    this.semaphore.Wait();

                var pads = this.getPads(pAsset);

                this.mengine.match(Cramos.Now()/*this.pricetime*/, this.assetPrices[pAsset.id], pads._long);
                this.mengine.match(Cramos.Now()/*this.pricetime*/, this.assetPrices[pAsset.id], pads._short);

                return true;
            }
            finally
            {
                if (pUseLocking)
                    this.semaphore.Release();
            }

            return false;
        }

        //    public DateTimeOffset getTime() => this.pricetime;
        public bool ping()
        {

            this.timeline.waitAndWork(1, null, "Ping Upstream");
            this.timeline.waitAndWork(-1, null, "Ping Downstream");

            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private (SEAssetPad _long, SEAssetPad _short) getPads(Asset pAsset)
        {
            if (this.pads.ContainsKey(pAsset.id) == false)
                this.pads.Add(pAsset.id, (new SEAssetPad(pAsset, SIDE.LONG), new SEAssetPad(pAsset, SIDE.SHORT)));

            return this.pads[pAsset.id];
        }

        public bool hasOpenOrders(Asset pA) => this.getPad(pA, SIDE.LONG).orders.Count() > 0 || this.getPad(pA, SIDE.LONG).orders.Count() > 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private SEAssetPad getPad(Asset pAsset, SIDE pSide)
        {
            var pads = this.getPads(pAsset);

            return pSide == SIDE.LONG ? this.pads[pAsset.id]._long : this.pads[pAsset.id]._short;
        }

        public ExchangeOrder.DIRECTION ReverseDirection(ExchangeOrder.DIRECTION pD) => (ExchangeOrder.DIRECTION)(((int)pD) * -1);

        int co = 0;

        public bool placeOrderFor(DateTimeOffset pClientTime, Asset pAsset, ExchangeOrder.SIDE pSide, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pOrderPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null, string pReservedID = null)
        {
            try
            {

                var success = true;

                this.timeline.waitAndWork(+1, pAsset, "PlaceOrder Upstream (" + pType.ToString() + ")", pClientTime);

                using (crono.start("RawPlaceOrder"))
                {
                    this.semaphore.WaitAsync();

                    lock (this.semaphore)
                    {
                        success = this.placeOrderForRaw(pClientTime, pAsset, pSide, pDirection, pType, pOrderPrice, pSize, pTrailingStop, pOptions, pImmediateTP, pImmediateSL, pReservedID);
                    }
                }

                return success;
            }
            finally
            {
                this.semaphore.Release();

                this.timeline.waitAndWork(-1, pAsset, "PlaceOrder downstream");
            }

            return false;
        }

        public bool placeOrderForRaw(DateTimeOffset pClientTime, Asset pAsset, ExchangeOrder.SIDE pSide, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pOrderPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null, string pReservedID = null)
        {

            var success = true;
            var prices = this.getPriceFor(pAsset);
            var pad = this.getPad(pAsset, (SIDE)pSide);
            var fillPrice = prices.price;
            Action<SimExchangeOrder> reactionAction = null;

            if (pType == ExchangeOrder.TYPE.MARKET && pImmediateTP.HasValue && (pSide == ExchangeOrder.SIDE.LONG && pImmediateTP < fillPrice) || (pSide == ExchangeOrder.SIDE.SHORT && pImmediateTP > fillPrice))
            {
                Log.warning("EXCHANGE", "WARNING: MARKET Order has TP which is colliding with prices");
                LogBook.addExchFeedback("PRICE COLLISION");
                return false;
            }

            if (pType == ExchangeOrder.TYPE.MARKET && pImmediateSL.HasValue && (pSide == ExchangeOrder.SIDE.LONG && pImmediateTP < fillPrice) || (pSide == ExchangeOrder.SIDE.SHORT && pImmediateTP > fillPrice))
            {
                Log.warning("EXCHANGE", "WARNING: MARKET Order has SL which is colliding with prices");
                LogBook.addExchFeedback("PRICE COLLISION");
                return false;
            }

            if (pType == ExchangeOrder.TYPE.LIMIT && (pSide == ExchangeOrder.SIDE.LONG && pOrderPrice > fillPrice) || (pSide == ExchangeOrder.SIDE.SHORT && pOrderPrice < fillPrice))
            {
                Log.warning("EXCHANGE", "WARNING: LIMIT Order Price would fill immediately");
                LogBook.addExchFeedback("PRICE INCOMPATIBLE");
                return false;
            }

            reactionAction = (SimExchangeOrder pOrder) =>
            {
                if (pOrder.state == ExchangeOrder.STATE.FILLED)
                {
                 //   Log.console("Reacting to order fill");

                    if (pImmediateTP != null)
                    {
                        this.reactOrder(pad, pImmediateTP.Value, pSize, pSide, this.ReverseDirection(pDirection), ExchangeOrder.FLAGS.REDUCE_ONLY, pOrder.id);
                    }

                    if (pImmediateSL != null)
                    {
                        this.reactOrder(pad, pImmediateSL.Value, pSize, pSide, this.ReverseDirection(pDirection), ExchangeOrder.FLAGS.REDUCE_ONLY, pOrder.id);
                    }
                }
            };

            var order = this.spawnOrder(pAsset, pOrderPrice, pSize, pSide, pDirection, ExchangeOrder.FLAGS.EMPTY, null, reactionAction);
            order.type = pType;
            
            if (LogBook.isEnabled())
            {
                //LogBook.entry.ts = Cramos.Now();
                LogBook.entry.price = (double)this.getPriceFor(pAsset).price;
                LogBook.addExchFeedback(order.ToString());
            }

            if (SimExchange.DEBUG)
                Log.exch("Current asset price is " + prices.price);

            order.cid = pReservedID;

            if (this.isValidOrder(pAsset, order) == false)
                return false;

            pad.post(order);

            if (this.mengine.match(Cramos.Now()/*this.pricetime*/, prices, pad) == false)
                return false;

          

            return success;
        }

        private void reactOrder(SEAssetPad pPad, Decimal pPrice, decimal pSize, ExchangeOrder.SIDE pSide, ExchangeOrder.DIRECTION pDir, ExchangeOrder.FLAGS pF, string pGroupTag)
        {
            var Order = this.spawnOrder(pPad.asset, pPrice, pSize, pSide, pDir, pF, pGroupTag);
            Order.type = ExchangeOrder.TYPE.LIMIT;
            pPad.post(Order);
            Order.state = ExchangeOrder.STATE.OPEN;
            this.sendOrderUpdate(new OrderUpdate(Order, Cramos.Now()/*this.getTime()*/));
        }

        public SimExchangeOrder spawnOrder(Asset pAsset, decimal? pPrice, decimal pSize, ExchangeOrder.SIDE pSide, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.FLAGS pFlags = ExchangeOrder.FLAGS.EMPTY, string pGroupTag = null, Action<SimExchangeOrder> pFillAction=null)
        {
            return new SimExchangeOrder()
            {
                account = this.cramos.getAccount(),
                id = (orderId++).ToString(),
                asset = pAsset.id,
                price = pPrice,
                size = pSize,
                type = ExchangeOrder.TYPE.MARKET,
                state = ExchangeOrder.STATE.OPEN,
                direction = pDirection,
                side = pSide,
                flags = pFlags,
                orderGroupTag = pGroupTag,
                fillAction = pFillAction
            };
        }

        public bool cancelOrder(DateTimeOffset pClientTime, string pSymbol, Guid pRID)
        {
            try
            {
                //this.timeline.enqueue()
                this.timeline.waitAndWork(+1, Cramos.get().getAsset(pSymbol), "CancelOrder Upstream", pClientTime);
                /*
#if !RELEASE
                Log.exch("Received order cancelation");// at (" + pClientTime + " " + pClientTime.Millisecond + ")");
#endif
                await this.semaphore.WaitAsync();

                //   Log.console("Canmcel order (" + pRID + ")");

                this.orders = this.orders.Where(x => x.rid != pRID).ToList();*/
            }
            finally
            {
                this.semaphore.Release();

                this.timeline.waitAndWork(-1, Cramos.get().getAsset(pSymbol), "CancelOrder Downstream");
            }

            return true;
        }


        public ExchangeOrder modifyOrder(DateTimeOffset pClientTime, ExchangeOrder pOrder, decimal? pPrice_OR_Trailing, decimal? pSize)
        {
            try
            {
                this.timeline.waitAndWork(+1, Cramos.get().getAsset(pOrder.asset), "ModifyOrder Upstream", pClientTime);
                /*
#if !RELEASE
                Log.exch("Received order modification");// at (" + pClientTime + " " + pClientTime.Millisecond + ")");
#endif

                await this.semaphore.WaitAsync();

                var order = this.orders.Where(x => x.rid == pOrder.rid).FirstOrDefault();

                order = order.clone();

                if (pPrice_OR_Trailing.HasValue)
                    order.price = pPrice_OR_Trailing;

                if (pSize.HasValue)
                    order.size = pSize;

                //Log.console("Modified order (" + pOrder.rid + ")");


                return order;*/
            }
            finally
            {
                /*this.semaphore.Release();
                */
                this.timeline.waitAndWork(-1, Cramos.get().getAsset(pOrder.asset), "ModifyOrder Downstream");
            }


            return null;
        }


        public bool cancelAllOrders(DateTimeOffset pClientTime)
        {
            try
            {
                this.timeline.waitAndWork(+1, null, "CancelAllOrders Upstream", pClientTime);

                /*
#if !RELEASE
                Log.exch("Received all order cancelation");// at (" + pClientTime + " " + pClientTime.Millisecond + ")");
#endif

                await this.semaphore.WaitAsync();
                this.orders.Clear();

                //                Log.console("Cancel all orders");
                */
            }
            finally
            {
                this.semaphore.Release();
                this.timeline.waitAndWork(-1, null, "CancelAllOrders Downstream");
            }

            return true;
        }


        public bool cancelAllOrders(DateTimeOffset pClientTime, string pSymbol)
        {

            this.timeline.waitAndWork(+1, null, "CancelAllOrdersFor Upstream", pClientTime);

            /*
#if !RELEASE
            Log.exch("Received all order cancelation for");// at (" + pClientTime + " " + pClientTime.Millisecond + ")");
#endif
            this.trailingPads = this.trailingPads.Where(x => x.Key.symbol != pSymbol).ToDictionary(x => x.Key, x => x.Value);
            this.orders = this.orders.Where(x => this.cramos.getAsset(pSymbol).id != x.asset).ToList();
            */

            this.timeline.waitAndWork(-1, null, "CancelAllOrdersFor Downstream");

            return true;
        }

        public void logState()
        {

        }


        public List<ExchangeOrder> getOpenOrders(DateTimeOffset pClientTime, string pSymbol = null, string pAccountIdentifier = null)
        {
            var orders = new List<ExchangeOrder>();

            try
            {
                this.timeline.waitAndWork(+1, null, "GetOpenOrders Upstream", pClientTime);


                foreach (var pad in this.pads)
                {
                    orders.AddRange(pad.Value._long.orders);
                    orders.AddRange(pad.Value._short.orders);
                }

                this.timeline.waitAndWork(-1, null, "GetOpenOrders Downstream");
            }
            finally
            {
            }

            return new List<ExchangeOrder>(orders);
        }
        public int getOpenOrdersCount()
        {
            int orders = 0;

            try
            {
                foreach (var pad in this.pads)
                {
                    orders += pad.Value._long.orders.Count();
                    orders += pad.Value._short.orders.Count();
                }
            }
            finally
            {
            }

            return orders;
        }

    }
}