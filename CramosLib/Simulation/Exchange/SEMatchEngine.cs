using Cramos.Framework.Simulation.Exchange;
using GDS.Extensions.ReflectionExtensions;
using System;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using Tensorflow;
using static Cramos.SimExchange;
namespace Cramos
{
    public class SEMatchingEngine
    {
        private SimExchange exchange;
        private List<string> dirties;

        private List<Action> actionQ;

        public SEMatchingEngine(SimExchange pExchange)
        {
            this.exchange = pExchange;
            this.dirties = new List<string>();
            this.actionQ = new List<Action>();
 
        }

        public static int co  =0;

        static decimal previousprevious;
         
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool match(DateTimeOffset pPriceTime, SimExchange.Prices pPrices, SEAssetPad pPad)
        {
            try
            {
                co++;
                var risingPrice = pPrices.price >= pPrices.previous;

                if (pPad.orders.Count() == 0)
                    return false;

                var siblings = new List<SimExchangeOrder>();

                if (pPad.orders.Count() == 2)
                {
                    var p1 = pPad.orders.First().price;
                    var p2 = pPad.orders[1].price;

                    if (pPrices.previous>p1 && pPrices.previous > p2)
                    {
                        throw new Exception("Price order inconsitency: p-2 = (" + previousprevious + ") p-1 (" + pPrices.previous + ") p (" + pPrices.price + ") with op 1 (" + p1 + ") and op 2 (" + p2 + ")");
                    }
                }
       

                previousprevious = pPrices.previous;

                //var broken = pPad.orders.Count() > 0 ? pPrices.price > pPad.orders.Min(X => X.price) : false;

                // Todo reversal is not efficient
                foreach (var order in (risingPrice ? pPad.rorders : pPad.orders))
                {                   
                    if (siblings.Contains(order))
                        continue;

                    if (this.analyse(order, pPrices, pPad))
                    {

                        //   Log.console("EO: " + co++);
                        //Log.console("Executing order "+order);
                        var ou = this.executeOrder(pPad, order, pPriceTime/*Cramos.Now()*/, pPrices);
                        this.exchange.sendOrderUpdate(ou);
                        dirties.Add(ou.rid);

                        var groupTag = (order as SimExchangeOrder).orderGroupTag;
                        if (groupTag != null)
                            siblings.AddRange(pPad.orders.Where(x => (x as SimExchangeOrder).orderGroupTag == groupTag));
                    }
                }

                foreach (var sibling in siblings)
                {
                    if (dirties.Contains(sibling.id))
                        continue;

                    var ou = this.cancelOrder(pPad, sibling, pPriceTime, pPrices);
                    this.exchange.sendOrderUpdate(ou);
                    dirties.Add(ou.rid);
                }

                pPad.filterOrders(dirties);

                foreach (var a in this.actionQ)
                    a();

                this.actionQ.Clear();
                
                return dirties.Count() > 0;
            }
            finally
            {
                dirties.Clear();
            }

            return false;             
        }

        private bool analyse(ExchangeOrder pOrder, SimExchange.Prices pPrices, SEAssetPad pPad)
        {
            if (pOrder.price.HasValue==false && pOrder.type==ExchangeOrder.TYPE.MARKET)
                return true;
            /*
            if (pOrder.price == 3.949m)
            {
                var h = true;
            }
            Log.console(pPrices.previous + " -> " + pPrices.price + " VS ORDER price " + pOrder.price);

            */

            if (pPrices.crosses(pOrder.price.Value))
                return true;
            /*
            if (pOrder.side == ExchangeOrder.SIDE.LONG && pPrices.price >= pOrder.price)
                return true;

            if (pOrder.side == ExchangeOrder.SIDE.LONG && pPrices.price >= pOrder.price)
                return true;
            */
            // ----

            return false;
        }

        private OrderUpdate cancelOrder(SEAssetPad pPad, SimExchangeOrder pOrder, DateTimeOffset pPriceTime, SimExchange.Prices pPrices)
        {
            var ou = new OrderUpdate((pOrder as SimExchangeOrder).clone(), pPriceTime)
            {
                account = this.exchange.account,
                remainingsize = 0,
                filledsize = 0,                
                datetime = pPriceTime,
            };

            ou.order.state = ExchangeOrder.STATE.CANCELED;
            pOrder.update = ou;

            return ou;
        }

        private OrderUpdate executeOrder(SEAssetPad pPad, SimExchangeOrder pOrder, DateTimeOffset pPriceTime, SimExchange.Prices pPrices)
        {
            var price = pOrder.price ?? pPrices.price;

            var ou = new OrderUpdate((pOrder as SimExchangeOrder).clone(), pPriceTime)
            {
                remainingsize = 0,
                filledsize = pOrder.size,
                averageprice = price,
                fees = this.exchange.calculateFeesFor(pPad.asset, price, pOrder.size.Value, pOrder.type),
            };

            pOrder.update = ou;

            
            var action = pPad.bookOrder(pPad, ou);
            if (action!= null)
                this.actionQ.add(action);

            return ou;
        }
         

       
 
    }
}

