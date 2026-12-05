using Bybit.Net.Clients;
using Bybit.Net.Enums;
using Bybit.Net.Objects;
using Bybit.Net.Objects.Models;
using Bybit.Net.Objects.Models.Socket.Spot;
using Bybit.Net.Objects.Models.Spot;
using Bybit.Net.Objects.Models.Spot.v3;
using Cramos.Commands;
using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.CommonObjects;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Sockets;
using ICSharpCode.SharpZipLib.Checksum;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Terminal.Gui;

namespace Cramos
{ 
    /***
     * 
     * Particularity, TakeProft & StopLoss etc, need signed size (-1, 1)
     * Bybit linear => USD Perpertuals on bybit
     */
    public class ByBitSpotClient : ByBitExchangeClient, ILogger
    {
        public override Feed.TYPE feeds => Feed.TYPE.ORDERBOOK | Feed.TYPE.TRADE | Feed.TYPE.QUOTE;
        public override Asset.TYPE flags => Asset.TYPE.SPOT;
        public ByBitSpotClient(Cramos pCramos) : base(pCramos)
        {

        }

        async public override Task<bool> sellAllPositions(string pAsset = null)
        {
            Log.info("BYBITSPOT", "Request to sell all positions, which is not supported on SPOT");
            return true;
            
            var result = await this.client().SpotApiV3.Account.GetBalancesAsync();
            if (result == null || result.Success == false)
            {
                Log.breach("Couldn't get positions for account (" + cramos.getAccount() + ") on bybit");
                return false;
            }

            var positions = result.Data.Where(x => x.Total > 0);

            Log.info("EXCHANGE", "(" + positions.Count() + ") positions to sell to reset account");

            foreach (var position in positions)
            {
               /* if (position.Cost == 0)
                    continue;*/

                if (pAsset != null && position.AssetName != pAsset)
                    continue;

                var callResult = await this.client().SpotApiV3.Trading.PlaceOrderAsync(position.AssetName, OrderSide.Sell, OrderType.Market, position.Total, null, TimeInForce.ImmediateOrCancel, IGNORE_COOKIE + Cramos.RealNow().ToUnixTimeMilliseconds());

                if (callResult.Success == false)
                    Log.breach("Couldn't sell all position during SellAll (" + position.AssetName + ") with error (" + callResult.Error.Message.ToString() + ") on bybit");
            }

            return true;
        }
        async public override Task<ExchangeOrder> modifyOrder(ExchangeOrder pOrder, decimal? pPrice_OR_Trailing, decimal? pSize)
        {
            /*
            var type = pOrder.getType();
            var asset = this.cramos.getAsset(pOrder.asset);

            if (pPrice_OR_Trailing.HasValue == false && pSize.HasValue == false)
            {
                Log.warning("BYBIT", "Modification on order (" + pOrder.rid + ") requested, but no changes, returning original");
                return pOrder;
            }

            if (type == ExchangeOrder.TYPE.STOPLOSS || type == ExchangeOrder.TYPE.TAKEPROFIT)
            {
                var result = await this.client(this.keyIdentifier).TradeApi.Trading.ModifyTriggerOrderAsync(pOrder.rid.Value, pSize, pPrice_OR_Trailing);


                if (result.Success == false)
                {
                    Log.error("BYBIT", "Exchange error with feedback (" + result.Error.Message.ToString() + ")");
                    return null;
                }

                return this.fromFTXOrder(asset, pOrder.id, result.Data);
            }


            if (type == ExchangeOrder.TYPE.MOVING_STOPLOSS)
            {
                var result = await this.client(this.keyIdentifier).TradeApi.Trading.ModifyTriggerOrderAsync(pOrder.rid.Value, pSize, null, null, pPrice_OR_Trailing);

                if (result.Success == false)
                {
                    Log.error("BYBIT", "Exchange error with feedback (" + result.Error.Message.ToString() + ")");
                    return null;
                }

                return this.fromFTXOrder(asset, pOrder.id, result.Data);
            }

            if (type == ExchangeOrder.TYPE.LIMIT || type == ExchangeOrder.TYPE.MARKET)
            {
                var result = await this.client(this.keyIdentifier).TradeApi.Trading.ModifyOrderAsync(pOrder.rid.Value, pPrice_OR_Trailing, pSize);

                if (result.Success == false)
                {
                    Log.error("BYBIT", "Exchange error with feedback (" + result.Error.ToString() + ")");
                    return null;
                } 

                return this.fromFTXOrder(asset, pOrder.id, result.Data);
            }
            */

            return null;
        }

        async public override Task<bool> cancelOrder(string pSymbol, Guid pRID)
        {
            var result = await this.client().SpotApiV3.Trading.CancelOrderAsync(pRID.ToLong());

            /*if (result.Success == false)
                result = await this.client(this.keyIdentifier).TradeApi.Trading.CancelTriggerOrderAsync(pRID);*/

            return result.Success;
        }
        /*
        async public Task<IEnumerable<BybitSymbol>> symbols()
        {
            var result = await this.client().SpotApiV3.ExchangeData.GetSymbolsAsync();
            result.Data.
            return result.Data;
        } 
        */


        private bool doesQualify(BybitSpotSymbolV3 pSymbol)
        {
            return pSymbol.Name.ToLower().Contains("test")==false;// return pSymbol.Name.ToLower().Contains(Settings.STABLE_COIN);
        }

        async override public Task<List<Asset>> fetchAssets(Assets pAssets)
        {

            var result = await this.client().SpotApiV3.ExchangeData.GetSymbolsAsync();

            if (result.Success == false || result.Data==null)
            {
                Log.breach("Error loading symbols on bybit");
                return null;
            }

    //        var minimum = await this.cramos.mod<Relay>().getAPI().getExchanges(this.getTardisName());

            var assets = new List<Asset>();

            foreach (var item in result.Data)
            {
                var a = pAssets.get(item.Name, EXCHANGE.BBS);

                if (a != null && pAssets.getPolicy().isMatch(a) == false)
                    continue;

                try
                {
                    //    Log.console(item.Type.ToString());

                    if (doesQualify(item))
                    {
                        Log.debug("BYBIT", "Fetching history data for (" + item.Name + ")");
                        
                        assets.Add(new Asset(item.Name)
                        {
                            //price = (double)item.LastPrice,
                            flags = 0,
                            position = null,
                            symbol = item.Name,
                            coin = item.BaseAsset, //extractCoin(item.Name),
                            name = item.Name,
                            exchange = ExchangeClient.EXCHANGE.BBS.ToString(),
                            quote = item.QuoteAsset,
                            //   minimum = minimum!=null ? minimum.AvailableSince : null,
                            /*   maximum = history?.Max(x => x.OpenTime),*/

                            //// NEED remake stuff, PRICE Precision , is of 

                            quoteprecision = item.QuotePrecision,
                            baseprecision = item.BasePrecision,
                            priceprecision = item.PricePrecision,

                            makerfee = 0, //item.MakerFee,   
                            takerfee = 0, // item.TakerFee,
                            type = (int) Asset.TYPE.SPOT, //SymbolType.Future ? Asset.TYPE.FUTURE : Asset.TYPE.SPOT)
                        });
                    }
                }
                catch (Exception e)
                {
                    Log.breach("Error during synching bybit (" + e.Message + ")");
                }
            }
            return assets;
        } 

        async override public Task<List<Account>> getAccountInformation()
        {
            // todo
            var result = await this.client().SpotApiV3.Account.GetBalancesAsync();

            if (result.Success == false)
                return null;

            var output = new List<Account>();
            //todo
            foreach (var account in result.Data) {

                output.Add(
                    new Account(ExchangeClient.EXCHANGE.BBS, account.AssetName, this.cramos.getAccount())
                    {
                        budget = account.Total,
                        free = account.Available,
                        updated = Cramos.Now(),
                        maxleverage = 1, //(decimal) this.cramos.mod<Config>().maxLeverage, //result.Data.Leverage
                    }
                );
            }

            return output;
        }

        async override public Task ping()
        {
            var result = await this.client().SpotApiV3.ExchangeData.GetServerTimeAsync();
        }

        async override public Task speedTest()
        {
            var result = await this.client().SpotApiV3.ExchangeData.GetServerTimeAsync();
        }

        async override public Task<List<ExchangeOrder>> getOpenOrders(string pSymbol = null)
        {            
            var orders = new List<ExchangeOrder>(); 

            if (pSymbol == null)
            {
                foreach (var asset in Cramos.get().getAssets().getSelected())
                {
                    var result = await getOpenOrders(asset.symbol);
                    if (result!=null && result.Count()>0)
                        orders.AddRange(result);
                }
            }
            else
            {
                var openResult = await this.client().SpotApiV3.Trading.GetOrdersAsync(pSymbol);
                if (openResult.Success && openResult.Data!=null)
                {
                    foreach (var order in openResult.Data)
                    {
                        if (order.Status == OrderStatus.New || order.Status == OrderStatus.PartiallyFilled || order.Status == OrderStatus.Created)
                        {
                            var asset = this.cramos.getAsset(order.Symbol);
                            if (asset != null)
                                orders.Add(this.fromBybitOrder(asset, order.ClientOrderId != null && order.ClientOrderId != "" ? long.Parse(order.ClientOrderId) : 0, order));
                        }
                    }
                }
            }
            /*
            var triggerResult = await this.client().UsdPerpetualApi.Trading.GetOpenConditionalOrdersRealTimeAsync(null);
            if (triggerResult.Success)
            {
                foreach (var order in triggerResult.Data)
                {
                    var asset = this.cramos.getAsset(order.Future);
                    if (asset != null)
                        orders.Add(this.fromFTXOrder(asset, -1, order));
                }
            }

            /*
       
            
            return orders;         
            */
            return orders;
        }

        async public override Task<bool> unsubscribeOrderUpdates(int pSubscriptionId)
        {

            await this.socket().UnsubscribeAsync(pSubscriptionId);

            return true;
        }

        /*
        async public Task<int?> subscribeToExecutions()
        {

            var result = await this.socket().UsdPerpetualStreams.SubscribeToUserTradeUpdatesAsync((async data =>
            {
                Log.file("bybitorders.log", cramos.getAccount() + "> " + JsonConvert.SerializeObject(data));

                //   Log.console("Received orderupdate");

                if (data == null || data.Data == null)
                    return;

                foreach (var rawOrder in data.Data)
                {
                     
                    var state = ExchangeOrder.STATE.NEW;

                    if (rawOrder.QuantityRemaining == 0)
                        state = ExchangeOrder.STATE.CLOSED;
                    /*
                    if (rawOrder.Status == OrderStatus.New || rawOrder.Status == OrderStatus.Created || rawOrder.Status == OrderStatus.PartiallyFilled)
                        state = ExchangeOrder.STATE.OPEN;

                    if (rawOrder.Status == OrderStatus.Canceled || rawOrder.Status == OrderStatus.PendingCancel)
                        state = ExchangeOrder.STATE.CANCELED;*/
        /*
                    Counters.get().OrderUpdates++;
                  

                    var asset = this.cramos.getAssets().get(rawOrder.Symbol, ExchangeClient.EXCHANGE.BYBIT);

                    if (asset != null)
                    {
                        var localID = rawOrder.ClientOrderId == "" ? Utils.getLongUniqueID() : long.Parse(rawOrder.ClientOrderId.Replace(IGNORE_COOKIE, ""));

                        var orderUpdate = new OrderUpdate(GuidHelper.Parse(rawOrder.Id), rawOrder.TradeTime, asset.id, cramos.getAccount())
                        {
                            id = localID,
                            rid = GuidHelper.Parse(rawOrder.Id),
                         //   averageprice = rawOrder.Price,
                            filledsize = (rawOrder.Side == OrderSide.Buy ? 1 : -1) * rawOrder.Quantity,
                            price = rawOrder.Price,
                            size = rawOrder.Quantity,
                            remainingsize = rawOrder.QuantityRemaining,
                            ordertype = (int)(rawOrder.IsMaker ? ExchangeOrder.TYPE.LIMIT : ExchangeOrder.TYPE.MARKET),
                            state = (int)state,
                            side = (int)(rawOrder.Side == OrderSide.Buy ? ExchangeOrder.DIRECTION.BUY : ExchangeOrder.DIRECTION.SELL),
/*                            sl = rawOrder.StopLoss,
                            tp = rawOrder.TakeProfit*//*
                        };


                        this.cramos.mod<Relay>().dispatchOrderUpdate(orderUpdate);

                       
                    }
                    else
                        Log.debug("BYBIT", "Received update for which no asset was found");

                }
            }));

            if (result.Success == false)
                return null;

            Log.info("BYBITchange", "Succesfully subscribed order channel over account (" + cramos.getAccount() + ")");

            return result.Data.Id;
        }

        */
        // We won't get trigger updates throught this channel, btw
        async public override Task<int?> subscribeToOrderUpdates()
        { 

            var result = await this.socket().SpotV3Api.SubscribeToUserOrdersUpdatesAsync(async data =>
            {
                Log.file("bybitordersspot.log", cramos.getAccount() + "> " + JsonConvert.SerializeObject(data));

             //   Log.console("Received orderupdate");

                if (data == null || data.Data == null)
                    return;
                //BybitSpotOrderUpdate
                var rawOrder = data.Data;
                    
                    /*
                    if (data.Data.ClientOrderId != null && data.Data.ClientOrderId.StartsWith(IGNORE_COOKIE))
                    {
                        Log.info("BYBIT", "Ignoring asset update by clientId magic cookie");
                        return;
                    }
                    */
                    var state = ExchangeOrder.STATE.NEW;

                    if (rawOrder.Status == OrderStatus.Filled)
                        state = ExchangeOrder.STATE.CLOSED;

                    if (rawOrder.Status == OrderStatus.New || rawOrder.Status == OrderStatus.Created || rawOrder.Status == OrderStatus.PartiallyFilled)
                        state = ExchangeOrder.STATE.OPEN;

                    if (rawOrder.Status == OrderStatus.Canceled || rawOrder.Status == OrderStatus.PendingCancel)
                        state = ExchangeOrder.STATE.CANCELED;

                    //Counters.get().OrderUpdates++;
                    //this.cramos.mod<Counter>().Input("OrderUpdates");

                    //Log.debug("FTX", "Received orderupdate "+JsonConvert.SerializeObject(data));

                    // rid vs id
                    var asset = this.cramos.getAssets().get(rawOrder.Symbol, ExchangeClient.EXCHANGE.BBS);

                    if (asset != null)
                    {
                        var localID = rawOrder.ClientOrderId == "" ? Utils.getLongUniqueID() : long.Parse(rawOrder.ClientOrderId.Replace(IGNORE_COOKIE, ""));

                        var orderUpdate = new OrderUpdate(GuidHelper.ToGuid(rawOrder.OrderId), rawOrder.CreateTime, asset.id, cramos.getAccount())
                        {
                            id = localID,
                            rid = GuidHelper.ToGuid(rawOrder.OrderId),
                           // averageprice = rawOrder.QuoteQuantityFilled,
                            filledsize = (rawOrder.Side == OrderSide.Buy ? 1 : -1) * rawOrder.TotalQuantityFilled, // basequantity is full cummulative
                            price = rawOrder.LastTradePrice,
                            size = rawOrder.Quantity,
                            remainingsize = rawOrder.Quantity-rawOrder.TotalQuantityFilled,
                            ordertype = (int)(rawOrder.Type == OrderType.Market ? ExchangeOrder.TYPE.MARKET : ExchangeOrder.TYPE.LIMIT),
                            state = (int)state,
                            side = (int)(rawOrder.Side == OrderSide.Buy ? ExchangeOrder.DIRECTION.LONG : ExchangeOrder.DIRECTION.SHORT),
                            sl = null,
                            tp = null
                        };

                        Log.info("TEST", JsonConvert.SerializeObject(rawOrder));

                        this.cramos.mod<Relay>().dispatchOrderUpdate(orderUpdate);
 
                    }
                    else
                        Log.debug("BYBIT", "Received update for which no asset was found");

         
            });

            if (result.Success == false)
                return null;

            Log.info("BYBITchange", "Succesfully subscribed order channel over account (" + cramos.getAccount() + ")");

            return result.Data.Id;
        }

        async public override Task<ExchangeOrder> placeOrderFor(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP=null, decimal? pImmediateSL=null)
        {
            if (pType == ExchangeOrder.TYPE.LIMIT || pType == ExchangeOrder.TYPE.MARKET)
                return await this.placeOrder(pAsset, pDirection, pType, pPrice, pSize, pOptions, pImmediateTP, pImmediateSL);
            else
                return await this.placeTriggerOrder(pAsset, pDirection, pType, pPrice, pSize, pTrailingStop, pOptions);
        }

        async public Task<ExchangeOrder> placeOrder(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null)
        {

            var type = pType == ExchangeOrder.TYPE.LIMIT ? OrderType.Limit : OrderType.Market;
            var side = pDirection.Equals(ExchangeOrder.DIRECTION.LONG) ? OrderSide.Buy : OrderSide.Sell;
            var immediate = type == OrderType.Market;
            var price = immediate ? null : (decimal?)pPrice;

            var postOnly = type == OrderType.Limit;
            var reduceOnly = pOptions.HasFlag(ExchangeOrder.FLAGS.REDUCE_ONLY);
            var reservedID = Utils.getLongUniqueID();
            var callResult = await client().SpotApiV3.Trading.PlaceOrderAsync(pAsset.symbol, side, type, pSize, price, immediate? TimeInForce.ImmediateOrCancel : TimeInForce.GoodTillCanceled, reservedID.ToString(), 0);

            Log.debug("EXCHANGE", "Placing (" + type.ToString() + ") order for (" + pAsset.fqsymbol + ") for side (" + side + ") with type (limit), size (" + pSize + ") at price (" + pPrice + ") on account (" + cramos.getAccount() + ")");

            if (callResult.Success == false)
            {
                Log.breach("Couldn't order (" + pAsset.fqsymbol + ") with error (" + callResult.Error.Message.ToString() + ") from bybit");
                return null;
            }

            return fromBybitOrder(pAsset, reservedID, callResult.Data);
        }
         
        private ExchangeOrder fromBybitOrder(Asset pAsset, long pReservedID, BybitSpotOrderBase pOrder)
        {

            var order = new ExchangeOrder()
            {
                id = pReservedID,
                updated = Cramos.Now(),
                account = cramos.getAccount(),
                asset = pAsset.id,
                rid = Guid.Parse(pOrder.Id),
                size = pOrder.Quantity,
                price = pOrder.Type == OrderType.Market ? null : pOrder.Price,
                direction = pOrder.Side == OrderSide.Buy ? (int)ExchangeOrder.DIRECTION.LONG : (int)ExchangeOrder.DIRECTION.SHORT,
                tp = null, //pOrder.stop == 0 ? null : pOrder.TakeProfit,
                sl =null// pOrder.StopLoss == 0 ? null : pOrder.StopLoss

            };

      /*      if (pOrder.ReduceOnly)
                order.flags = (long)(order.getFlags() | ExchangeOrder.FLAGS.REDUCE_ONLY);
      */
            /*  if (pOrder.i)
                  order.flags = (long) (order.getFlags() | ExchangeOrder.FLAGS.IOC);*/

            if (pOrder.Type == OrderType.Market)
                order.type = (int)ExchangeOrder.TYPE.MARKET;

            if (pOrder.Type == OrderType.Limit)
                order.type = (int)ExchangeOrder.TYPE.LIMIT;

    
            /*
            order.price = pOrder.TriggerPrice;

            //trailingstop = pTrailingStop,

            if (pOrder.StopLoss.HasValue)
                order.type = (int)ExchangeOrder.TYPE.STOPLOSS;

            if (pOrder.TakeProfit.HasValue)
                order.type = (int)ExchangeOrder.TYPE.TAKEPROFIT;
            
            if (pOrder.TriggerType == TriggerOrderType.TakeProfit)
                order.type = (int)ExchangeOrder.TYPE.MOVING_STOPLOSS;

            if (pOrder.Status == TriggerOrderStatus.Open)
                order.state = (int)ExchangeOrder.STATE.OPEN;

            if (pOrder.Status == TriggerOrderStatus.Canceled)
                order.state = (int)ExchangeOrder.STATE.CANCELED;

            order.trailingstop = pOrder.TrailValue.HasValue ? Math.Abs(pOrder.TrailValue.Value) : null;
            */

            return order;
        }
         
        private bool handleOrderError(CryptoExchange.Net.Objects.WebCallResult<BybitOrder> pResult, Position pPosition)
        {
            Log.breach("Had order error (" + (pResult.Error?.Message ?? "empty") + ") with position (" + Utils.Unpack(pPosition.asset) + ")");

            return true;
        }

        async override public Task<bool> cancelAllOrders(string pSymbol=null)
        {

            if (pSymbol == null)
            {
                foreach (var asset in Cramos.get().getAssets().getSelected())
                {
                    var result = await cancelAllOrders(asset.symbol);
                    if (result = false)
                        return false;
                }
            }
            else
            { 
                var callResult = await client().SpotApiV3.Trading.CancelMultipleOrderAsync(pSymbol);

                if (callResult.Success == false)
                    return false;

                Log.trace("ORDER", "Wiped all orders for (" + pSymbol + ")");

                /*
                var result = await client().UsdPerpetualApi.Trading.GetOpenTriggerOrdersAsync(pSymbol);

                if (result.Success == false)
                    return false;


                if (result.Data.Count() > 0)
                {
                    foreach (var torder in result.Data)
                    {
                        await client().TradeApi.Trading.CancelTriggerOrderAsync(torder.Id);
                    }
                }*/

                Log.trace("ORDER", "Wiped all trigger orders for (" + pSymbol + ")");
            }

            return true;
        }

        /*
        async override public Task<bool> cancelAllOrders()
        {
            var callResult = await client().UsdPerpetualApi.Trading.order();

            if (callResult.Success)
            {
                Log.trace("ORDER", "Wiped all orders");
                return false;
            }

            return true;
        }*/




        async public Task<ExchangeOrder> placeTriggerOrder(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pLimitPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY)
        {
            /*
                       var side = pDirection.Equals(ExchangeOrder.DIRECTION.BUY) ? OrderSide.Buy : OrderSide.Sell;

                       TriggerType? type = null;
                       var reduceOnly = pOptions.HasFlag(ExchangeOrder.FLAGS.REDUCE_ONLY);
                       decimal? trailValue = null;
                       if (pType.Equals(ExchangeOrder.TYPE.TAKEPROFIT))
                           type = TriggerOrderType.TakeProfit;

                       if (pType.Equals(ExchangeOrder.TYPE.STOPLOSS) && pLimitPrice.HasValue)
                           type = TriggerOrderType.Stop;

                       if (pType.Equals(ExchangeOrder.TYPE.MOVING_STOPLOSS) && pTrailingStop.HasValue)
                       {
                           trailValue = Math.Abs((Decimal)pTrailingStop.Value);
                           trailValue = side == OrderSide.Sell ? -trailValue : trailValue;

                           type = TriggerOrderType.TrailingStop;
                       }

                       if (type.HasValue == false)
                       {
                           Log.error("BYBIT", "Couldn't place order, as no final type reached");
                           return null;
                       }

                       Log.info("EXCHANGE", "Placing trigger order for (" + pAsset.fqsymbol + ") for side (" + side + ") with type (" + type + "), size (" + pSize + ") at price (" + pLimitPrice + ") or trailvalue (" + trailValue + ")");

                       var reservedID = Utils.getLongUniqueID();

                       //var callResult = await client.TradeApi.Trading.PlaceOrderAsync(pSymbol, side, type, (decimal)pSize, true, null, (decimal)pPrice);

                       /*
                       if (callResult.Success == false)
                       {
                           Log.error("ORDER", "Couldn't make trigger order (" + pAsset.fqsymbol + ") at price (" + pAsset.price + ") of type (" + type.ToString() + ") at price (" + (pLimitPrice.HasValue ? pLimitPrice.Value.ToString() : "none") + ") with trailstop (" + (trailValue.HasValue ? trailValue.Value.ToString() : "none") + ") with error (" + callResult.Error.Message.ToString() + ")");
                           return null;
                       }

                       return this.fromFTXOrder(pAsset, reservedID, callResult.Data);
              */
            return null;
        }

        async public override Task<bool> setLeverage(double pLeverage)
        {
            return true;
        }

        async public override Task<DateTimeOffset?> getServerTime()
        {

            var result = await this.client().SpotApiV3.ExchangeData.GetServerTimeAsync();

            if (result.Success == false)
            {
                Log.breach("Error getting server time on bybit");
                return null;
            }

            return new DateTimeOffset(result.Data);
        }
        /*

        async public override Task<List<(string account, string symbol, Decimal size, Decimal cost)>> getOpenPositions()
        {
            var result = await this.client().SpotApiV3.Account.GetBalancesAsync();

            if (result.Success == false)
            {
                Log.breach("Couldn't fetch positions on bybit");
                return null;
            }

            var m = new Matrix(20);

            var positions = result.Data.Where(x => x.Available > 0);

            m.addFrom<BybitPositionUsd, string>(positions, x => x);
            m.addFrom<BybitPositionUsd, Decimal>(positions, x => ((double)x).R(4));
 

            return positions.Select(x => (cramos.getAccount(), x.Symbol, x.Quantity, x.EntryPrice)).ToList();
        }

 */
        /*
        async public Task<List<BybitKline>> getHistory(string pSymbol, Candles.RES pResolution, DateTimeOffset? pStartTime)
        {
            var kline = (KlineInterval)((int)pResolution);
            var starttime = pStartTime;

            var size = History.getSizeFor(pResolution, Cramos.HISTORY_POLICY.STORAGE);
            starttime = starttime ?? Cramos.Now().AddSeconds(-((int)pResolution) * size);

            Log.debug("MARKET", "Fetching for (" + pSymbol + ") market data over resolution (" + pResolution.ToString() + ") from start (" + (pStartTime.HasValue ? pStartTime.ToString() : "ALL") + ") set to (" + starttime.ToString() + ")");

            //            var client = getClient();

            var data = await client().UsdPerpetualApi.ExchangeData.GetKlinesAsync(pSymbol, kline, pStartTime.Value.DateTime);

            if (data.Success == false)
                return null;

            var headers = data.ResponseHeaders.ToDictionary(x => x.Key, x => x.Value); // (kvp => kvp.Value.Select(v => (name: kvp.Key, value: v))).ToDictionary(x => x.name, x => x.value);
            //var test = data.ResponseHeaders.SelectMany(kvp => kvp.Value.Select(v => (name: kvp.Key, value: v))).ToDictionary(x => x.name, x => x.value);

            var dataset = data.Data.OrderBy(x => x.OpenTime).ToList();

            return dataset;

            /*
            for (var i = 0; i < dataset.Count(); i++)
            {
                var item = dataset[i];
                var closureTS = DateTimeOffset.Parse(headers["Date"].First());
                var end = item.OpenTime.AddSeconds((int)pResolution).AddMilliseconds(-1);
                var isClosed = (i + 1 == dataset.Count()) && end > closureTS;

             //   pHistory.OpenTime(pID, pResolution, item.OpenTime, isClosed ? closureTS : end, (double)item.HighPrice, (double)item.LowPrice, (double)item.OpenPrice, (double)item.ClosePrice, (double)item.Volume);
            }
            */

        //}
        /*
        async static public Task<bool> fetchMarketData(History pHistory, string pSymbol, KlineInterval pKlineInterval, Candles.RES pResolution)
        {
            var client = getClient();
            var data = await client.GetKlinesAsync(pSymbol, pKlineInterval);
            
            if (data.Success == false)
                return false;

            foreach (var item in data.Data)
            {
                var candle = pHistory.inject(pSymbol, pResolution, item.StartTime, (double)item.High, (double)item.Low, (double)item.Open, (double)item.Close);
                if (candle != null)
                    candle.Volume = item.Volume ?? 0;
            }

            return true;
        }*/
        /*
        async public override Task<bool> spool(DateTimeOffset pStart, DateTimeOffset pStop)
        {
            this.cramos.mod<Tardis>().spoolStream(this, this.eq.ingest, pStart, pStop);

            return true;
        }
        */
        /*
        async public override Task<bool> subscribe(/*, Action<TradeUpdate> pCB*//*)
        {

            this.cramos.mod<Tardis>().startStream(this, this.eq.ingest);*/
        /*
                    if (await this.subscribeToOrderBook(pAsset) == false)
                        return false;

                    if (await this.subscribeTradeStream(pAsset/*, pCB*//*) == false)
                    {
                        await this.unsubscribe(pAsset);
                        return false;
                    }
                    *//*
                    return true;
                }
                */

        /*
          async public override Task<bool> unsubscribe()
      {
          this.cramos.mod<Tardis>().stopStream(this);

          /*
          if (this.subscriptions.ContainsKey(pAsset.id))
              await socket().UnsubscribeAsync(this.subscriptions[pAsset.id]);

          if (this.obSubscriptions.ContainsKey(pAsset.id))
              await socket().UnsubscribeAsync(this.obSubscriptions[pAsset.id]);
          */
        /*            if (this.obs.ContainsKey(pAsset.id))
                        this.obs.Remove(pAsset.id);*/
        /*
        return true;
    }*/


        public override string getTardisName()
        {
            return "bybit-spot";
        }
    }
}
