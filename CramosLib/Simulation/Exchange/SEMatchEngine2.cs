using System;
using System.Runtime.CompilerServices;
using static Cramos.SimExchange;
namespace Cramos
{
    public class SEMatchingEngine2
    {
        SimExchange exchange;
        public SEMatchingEngine2(SimExchange pExchange)
        {
            this.exchange = pExchange;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public OrderUpdate match(DateTimeOffset pPriceTime, SimExchange.Prices pPrices, SEAssetPad pPad)
        {
            if (pPad.orders.Count() == 0)
                return null;
             
            var methodChanges = false;

            for (int i = 0; i < pPad.orders.Values.Count(); i++)
            {

                if (this.orders[i].asset.Equals(pAsset.id) == false || this.orders[i].isFinished)
                    continue;

                if (this.analyzeOrder(pAsset, this.orders[i], this.getPositionFor(pAsset)))
                    methodChanges = true;

                if (methodChanges)
                    this.orders = this.orders.Where(x => x.isFinished == false).ToList();

            }


            return null;
        }

        private OrderUpdate executeOrder(ExchangeOrder pOrder, ExchangeOrder.STATE pNewState)
        {
            var result = new OrderUpdate(pID.ToGuid(), this.exchange.getTime().AddTicks(1), pAsset.id, cramos.getAccount())
            {
                id = pID, //pID,
                rid = pID.ToGuid(), //pID,
                state = (int)pState,
                price = pPrice,
                size = pSize,
                side = pSide,
                remainingsize = 0,
                filledsize = pSize,
                //averageprice = pPrice,
                //             hint = pHint
            };

        }
         
        private bool analyzeOrder(Asset pAsset, ExchangeOrder pOrder, Position pPosition)
        {

            if (this.analyzeMarketFills(pAsset, pOrder, pPosition))
                return true;

            if (this.analyzeLimitFills(pAsset, pOrder, pPosition))
                return true;

            if (this.analyzeTrailingStop(pAsset, pOrder, pPosition))
                return true;

            if (this.analyzeTakeProfit(pAsset, pOrder, pPosition))
                return true;

            if (this.analyzeStopLoss(pAsset, pOrder, pPosition))
                return true;
             
            return false;
        }


        private void bookOrder(SEAssetPad pPad, ExchangeOrder pOrder)
        {
            if (pOrder.getState() != ExchangeOrder.STATE.CANCELED)
            {
                if (pOrder.isLong)
                {
                    pPosition.size += Math.Abs(pOrder.size.Value);
                    pPosition.buysize += Math.Abs(pOrder.size.Value);
                }

                if (pOrder.isShort)
                {
                    pPosition.size -= Math.Abs(pOrder.size.Value);
                    pPosition.sellsize += Math.Abs(pOrder.size.Value);
                }
            }


            pOrder.state = (int)pState;

            this.sendOrderUpdate(pAsset, pOrder.id, pState, pOrder.price, pOrder.size, pOrder.direction/*, pOrder.hint*/);
        }

        private bool analyzeStopLoss(Asset pAsset, ExchangeOrder pOrder, Position pPosition)
        {

            var price = this.getPriceFor(pAsset).price;
            var didHit = (pOrder.isShort && pOrder.isType(ExchangeOrder.TYPE.STOPLOSS) && (Decimal)price <= pOrder.price)
                                || (pOrder.isLong && pOrder.isType(ExchangeOrder.TYPE.STOPLOSS) && (Decimal)price >= pOrder.price);

            if (didHit == false)
                return false;

            if (isValidOrder(pAsset, pOrder, pPosition) == false)
                return SILENT_FAIL;

#if !RELEASE
            Log.exch("[" + pOrder.id + "] Simulated stop loss on [" + pOrder.ToString() + "] position for (" + pAsset.fqsymbol + ") @ price (" + price + ")  with pricetime " + this.pricetime.sms());
#endif

            pOrder.state = (int)ExchangeOrder.STATE.CLOSED;

            var order = pOrder.clone();
            //order.price = price;
            order.type = (int)ExchangeOrder.TYPE.MARKET;
            order.id = orderId++;
            order.rid = order.id.ToGuid();

            /*         if (Broker.HINTS_ALLOWED)
                         order.hint = pOrder.rid.Value;*/

            this.bookOrder(pAsset, order, pPosition, ExchangeOrder.STATE.CLOSED);

            return true;
        }
        /*
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool analyzeTakeProfit(Asset pAsset, ExchangeOrder pOrder, Position pPosition)
        {
            var price = this.getPriceFor(pAsset).price;

            var didHit = (pOrder.isShort && pOrder.isType(ExchangeOrder.TYPE.TAKEPROFIT) && price >= pOrder.price)
                                || (pOrder.isLong && pOrder.isType(ExchangeOrder.TYPE.TAKEPROFIT) && price <= pOrder.price);

            if (didHit == false)
                return false;

            if (isValidOrder(pAsset, pOrder, pPosition) == false)
                return SILENT_FAIL;

#if !RELEASE
            Log.exch("[" + pOrder.id + "] Simulated taking profit on [" + pOrder.ToString() + "] position for (" + pAsset.fqsymbol + ") @  price (" + price + ")  with pricetime " + this.pricetime.sms());
#endif

            pOrder.state = (int)ExchangeOrder.STATE.CLOSED;

            var order = pOrder.clone();

            //order.price = price;
            order.type = (int)ExchangeOrder.TYPE.MARKET;
            order.id = orderId++;
            order.rid = order.id.ToGuid();
 


            this.bookOrder(pAsset, order, pPosition, ExchangeOrder.STATE.CLOSED);

            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool analyzeMarketFills(Asset pAsset, ExchangeOrder pOrder, Position pPosition)
        {
            if (!(pOrder.isFinished == false && pOrder.getType() == ExchangeOrder.TYPE.MARKET))
                return false;

#if !RELEASE
            Log.exch("Simulated market fill on [" + pOrder.ToString() + "] for (" + pAsset.fqsymbol + ") @ price (" + this.getPriceFor(pAsset).price.R(5) + ") and price time (" + this.pricetime.sms() + ") #########");
#endif

            pOrder.price = this.getPriceFor(pAsset).price;

            this.bookOrder(pAsset, pOrder, pPosition, ExchangeOrder.STATE.CLOSED);

            if (pOrder.tp.HasValue)
                pPosition.TP = pOrder.tp.Value;

            if (pOrder.sl.HasValue)
                pPosition.SL = pOrder.sl.Value;


            return true;
        }
 
     
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private bool analyzePositionSLTP(Asset pAsset, Position pPosition)
  {
      var price = this.getPriceFor(pAsset).price;

      if (pPosition.size == 0)
          return false;

      if (pPosition.SL.HasValue)
      {
          var didHit = (pPosition.isLong && (Decimal)price <= pPosition.SL)
                              || (pPosition.isShort && (Decimal)price >= pPosition.SL);

          if (didHit)
          {

              var side = (int)(pPosition.isLong ? ExchangeOrder.DIRECTION.SELL : ExchangeOrder.DIRECTION.BUY);
              var size = Math.Abs(pPosition.size);

              if (pPosition.isLong)
                  pPosition.sellsize += Math.Abs(pPosition.size);
              else
                  pPosition.buysize += Math.Abs(pPosition.size);

              pPosition.size = 0;

              this.sendOrderUpdate(pAsset, Utils.getLongUniqueID(), ExchangeOrder.STATE.CLOSED, pPosition.SL, Math.Abs(pPosition.size), (int)(pPosition.isLong ? ExchangeOrder.DIRECTION.SELL : ExchangeOrder.DIRECTION.BUY));

              return true;
          }
      }

      if (pPosition.TP.HasValue)
      {
          //Log.console("PRICE ("+price+") vs TP (" + pPosition.TP + ")");

          var didHit = (pPosition.isLong && (Decimal)price >= pPosition.TP)
                              || (pPosition.isShort && (Decimal)price <= pPosition.TP);

          if (didHit)
          {

              var side = (int)(pPosition.isLong ? ExchangeOrder.DIRECTION.SELL : ExchangeOrder.DIRECTION.BUY);
              var size = Math.Abs(pPosition.size);

              if (pPosition.isLong)
                  pPosition.sellsize += Math.Abs(pPosition.size);
              else
                  pPosition.buysize += Math.Abs(pPosition.size);

              pPosition.size = 0;

              this.sendOrderUpdate(pAsset, Utils.getLongUniqueID(), ExchangeOrder.STATE.CLOSED, pPosition.TP, size, side);

              return true;
          }
      }

      return false;
  }



  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private bool analyzeDirectTPSL(Asset pAsset, ExchangeOrder pOrder, Position pPosition)
  {
      if (!(pOrder.isFinished == false && pOrder.getType() == ExchangeOrder.TYPE.LIMIT))
          return false;

      var prices = this.getPriceFor(pAsset);
      var prev = prices.previous;
      var price = prices.price;

      if (prev == 0)
          return false;

      var isTP = (pOrder.isLong && price >= pOrder.tp) || (pOrder.isShort && price <= pOrder.tp);
      var isSL = (pOrder.isShort && price >= pOrder.sl) || (pOrder.isLong && price <= pOrder.sl);
      if (isTP || isSL)
      {             
          pOrder.price = price;

#if !RELEASE
          Log.exch("[" + pOrder.id + "] Simulated immediate tp/sl fill on [" + pOrder.ToString() + "] for (" + pAsset.fqsymbol + ") @ price (" + price.R(5) + ") ### with pricetime " + this.pricetime.sms());
#endif                

          if (pOrder.isLong)
              pPosition.sellsize += pPosition.size;

          if (pOrder.isShort)
              pPosition.buysize += pPosition.size;

          var positionSize = pPosition.size;

          pPosition.size = 0;

          this.sendOrderUpdate(pAsset, pOrder.id, ExchangeOrder.STATE.CLOSED, pOrder.price, positionSize, (int) (pOrder.isLong ? ExchangeOrder.DIRECTION.SELL : ExchangeOrder.DIRECTION.BUY) /*, pOrder.hint*///);
        /*
                return true;
            }


            return false;
        }*/

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool analyzeLimitFills(Asset pAsset, ExchangeOrder pOrder, Position pPosition)
        {
            if (!(pOrder.isFinished == false && pOrder.getType() == ExchangeOrder.TYPE.LIMIT))
                return false;

            var prices = this.getPriceFor(pAsset);
            var prev = prices.previous;
            var price = prices.price;

            if (prev == 0)
                return false;

            if (pOrder.isLong && pOrder.price < price)
                return false;

            if (pOrder.isShort && pOrder.price > price)
                return false;

            pOrder.price = price;

            /*
            if (!(pOrder.price >= prev && pOrder.price <= now))
                return false;

            if (!(pOrder.price <= prev && pOrder.price >= now))
                return false;
            */
            //(pOrder.isLong && (decimal)pAsset.price >= pOrder.price) || (pOrder.isShort && (decimal)pAsset.price <= pOrder.price))))
            //

            if (isValidOrder(pAsset, pOrder, pPosition) == false)
                return SILENT_FAIL;
#if !RELEASE
            Log.exch("[" + pOrder.id + "] Simulated limit fill on [" + pOrder.ToString() + "] for (" + pAsset.fqsymbol + ") @ price (" + price.R(5) + ") ### with pricetime " + this.pricetime.sms());
#endif

            if (pOrder.tp.HasValue)
                pPosition.TP = pOrder.tp.Value;

            if (pOrder.sl.HasValue)
                pPosition.SL = pOrder.sl.Value;

            this.bookOrder(pAsset, pOrder, pPosition, ExchangeOrder.STATE.CLOSED);

            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool analyzeTrailingStop(Asset pAsset, ExchangeOrder pOrder, Position pPosition)
        {

            if (!(pOrder.isType(ExchangeOrder.TYPE.MOVING_STOPLOSS) && this.trailingPads.ContainsKey(pAsset)))
                return false;

            var didTrailingStopLossHit = false;
            var trailValue = pOrder.trailingstop.Value * pAsset.quoteprecision;
            var price = this.getPriceFor(pAsset).price;

            if (pOrder.isShort && this.trailingPads[pAsset] < price)
            {
                this.trailingPads[pAsset] = price;
            }

            if (pOrder.isLong && this.trailingPads[pAsset] > price)
            {
                this.trailingPads[pAsset] = price;
            }


            var gapSignificant = Math.Abs(this.trailingPads[pAsset] - price) >= Math.Abs(trailValue);

            if (pOrder.isLong && this.trailingPads[pAsset] < price && gapSignificant)
            {
                didTrailingStopLossHit = true;
                price = this.trailingPads[pAsset] + Math.Abs(trailValue);
            }

            if (pOrder.isShort && this.trailingPads[pAsset] > price && gapSignificant)
            {
                didTrailingStopLossHit = true;
                price = this.trailingPads[pAsset] - Math.Abs(trailValue);
            }

            if (didTrailingStopLossHit == false)
                return false;

#if !RELEASE
            Log.exch("[" + pOrder.id + "] Simulated trailing stop loss on [" + pOrder.ToString() + "] position for (" + pAsset.fqsymbol + ") @ price (" + price.R(5) + ")  with pricetime " + this.pricetime.sms());
#endif

            this.trailingPads.Remove(pAsset);

            if (isValidOrder(pAsset, pOrder, pPosition) == false)
                return SILENT_FAIL;

            //pOrder.price = price;

            pOrder.state = (int)ExchangeOrder.STATE.CLOSED;

            var order = pOrder.clone();

            order.price = price;
            order.type = (int)ExchangeOrder.TYPE.MARKET;
            order.id = orderId++;
            order.rid = order.id.ToGuid();

            /*      if (Broker.HINTS_ALLOWED)
                      order.hint = pOrder.rid.Value;*/

            this.bookOrder(pAsset, order, pPosition, ExchangeOrder.STATE.CLOSED);

            return true;

        }
    }
}

