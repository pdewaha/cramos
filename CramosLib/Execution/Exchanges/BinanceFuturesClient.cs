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
using Binance.Net.Clients;
using Binance.Net.Clients.SpotApi;
using Binance.Net.Objects;
using System.Security.Principal;
using Binance.Net.Objects.Models.Spot;
using Binance.Net.Enums;
using Binance.Net.Objects.Models;
using Binance.Net.Objects.Models.Spot.Socket;
using Binance.Net.Objects.Models.Futures;
using Binance.Net.Objects.Options;

namespace Cramos
{

    // testnet https://www.binance.com/en/support/faq/how-to-test-my-functions-on-binance-testnet-ab78f9a1b8824cf0a106b4229c76496d

    public class BinanceFuturesClient : ExchangeClient, ILogger
    {
        public override Feed.TYPE feeds => Feed.TYPE.QUOTE | Feed.TYPE.LIQUIDATION | Feed.TYPE.FUNDINGFEE | Feed.TYPE.ORDERBOOK | Feed.TYPE.TRADE;
        protected const string IGNORE_COOKIE = "IGNORE";

        public override Asset.TYPE flags => Asset.TYPE.SPOT;

        protected Binance.Net.Clients.BinanceRestClient _client;
        protected BinanceSocketClient _socket;

        public BinanceFuturesClient(Cramos pCramos) : base(pCramos)
        {

        }


        async public override Task<bool> sellAllPositions(string pAsset = null)
        {
            Log.info("bif", "Request to sell all positions, which is not supported on SPOT");
            return true;
        }

        async public override Task<ExchangeOrder> modifyOrder(ExchangeOrder pOrder, decimal? pPrice_OR_Trailing, decimal? pSize)
        {
            return null;
        }

        async public override Task<bool> cancelOrder(string pSymbol, Guid pRID)
        {
            var result = await this.client().UsdFuturesApi.Trading.CancelOrderAsync(pSymbol, pRID.ToLong());

            /*if (result.Success == false)
                result = await this.client(this.keyIdentifier).TradeApi.Trading.CancelTriggerOrderAsync(pRID);*/

            return result.Success;
        }



        async override public Task<List<Asset>> fetchAssets(Assets pAssets)
        {

            var result = await this.client().UsdFuturesApi.ExchangeData.GetExchangeInfoAsync();

            if (result.Success == false || result.Data == null)
            {
                Log.breach("Error loading symbols on bif");
                return null;
            }

            //     var minimum = (await this.cramos.mod<Relay>().getAPI().getExchanges(this.getTardisName())).FirstOrDefault();

            var assets = new List<Asset>();


            foreach (var item in result.Data.Symbols)
            {
                var a = pAssets.get(item.Name, EXCHANGE.BIF);

                if (a != null && pAssets.getPolicy().isMatch(a) == false)
                    continue;

                try
                {
                    //    Log.console(item.Type.ToString());

                    if (doesQualify(item))
                    {

                        await Task.Delay(1000);

                        var fees = await this.client().UsdFuturesApi.Account.GetUserCommissionRateAsync(item.Name);
                        //                        var fees = feeRes != null && feeRes.Success && feeRes.Data.Where(x => x.Symbol == item.Name).Count() > 0 ? feeRes.Data.Where(x => x.Symbol == item.Name).First() : null;

                        Log.debug("BIF", "Fetching history data for (" + item.Name + ")");

                        var tickSize = item.Filters.Where(x => x.FilterType == SymbolFilterType.Price).FirstOrDefault() as Binance.Net.Objects.Models.Futures.BinanceSymbolPriceFilter;
                        if (tickSize == null)
                        {
                            Log.debug("BIF", "Ignoring (" + item.Name + ") as no price filter found");
                            continue;
                        }

                        assets.Add(new Asset(item.Name)
                        {
                            //price = (double)item.LastPrice,
                            flags = 0,
                            position = null,
                            symbol = item.Name,
                            coin = item.BaseAsset, //extractCoin(item.Name),
                            name = item.Name,
                            exchange = ExchangeClient.EXCHANGE.BIF.ToString(),
                            quote = item.QuoteAsset,
                            //   minimum = minimum!=null ? minimum.AvailableSince : null,
                            /*   maximum = history?.Max(x => x.OpenTime),*/
                            quoteprecision = (decimal)Math.Pow(10, -item.QuoteAssetPrecision),
                            baseprecision = (decimal)Math.Pow(10, -item.BaseAssetPrecision),
                            priceprecision = tickSize.TickSize,
                            makerfee = fees != null ? fees.Data.MakerCommissionRate : 0, //item.MakerFee,   
                            takerfee = fees != null ? fees.Data.TakerCommissionRate : 0, // item.TakerFee,
                            type = (int)Asset.TYPE.SPOT, //SymbolType.Future ? Asset.TYPE.FUTURE : Asset.TYPE.SPOT)
                        });
                    }
                }
                catch (Exception e)
                {
                    Log.breach("Error during synching bif (" + e.Message + ")");
                }
            }
            return assets;
        }
        private bool doesQualify(BinanceFuturesUsdtSymbol pSymbol)
        {
            if ((pSymbol.Name.ToLower().Contains("test") == false && pSymbol.Status == SymbolStatus.Trading) == false)
                return false;// return pSymbol.Name.ToLower().Contains(Settings.STABLE_COI

            if ((decimal)Math.Pow(10, -pSymbol.QuoteAssetPrecision) < 0.00000001m)
                return false;

            return true;
        }
        async override public Task<List<Account>> getAccountInformation()
        {
            // todo
            var result = await this.client().UsdFuturesApi.Account.GetBalancesAsync();

            if (result.Success == false)
                return null;

            var output = new List<Account>();
            //todo
            foreach (var account in result.Data)
            {

                output.Add(
                    new Account(ExchangeClient.EXCHANGE.BBS, account.Asset, this.cramos.getAccount())
                    {
                        budget = account.WalletBalance,
                        free = account.AvailableBalance,
                        updated = Cramos.Now(),
                        maxleverage = 1, //(decimal) this.cramos.mod<Config>().maxLeverage, //result.Data.Leverage
                    }
                );
            }

            return output;
        }

        async override public Task ping()
        {
            var result = await this.client().UsdFuturesApi.ExchangeData.GetServerTimeAsync();
        }

        async override public Task speedTest()
        {
            var result = await this.client().UsdFuturesApi.ExchangeData.GetServerTimeAsync();
        }

        async override public Task<List<ExchangeOrder>> getOpenOrders(string pSymbol = null)
        {
            var orders = new List<ExchangeOrder>();

            if (pSymbol == null)
            {
                foreach (var asset in Cramos.get().getAssets().getSelected())
                {
                    var result = await getOpenOrders(asset.symbol);
                    if (result != null && result.Count() > 0)
                        orders.AddRange(result);
                }
            }
            else
            {/*
                var openResult = await this.client().UsdFuturesApi.Trading.GetOrdersAsync(pSymbol);
                if (openResult.Success && openResult.Data!=null)
                {
                    foreach (var order in openResult.Data)
                    {
                        if (order.Status == OrderStatus.New || order.Status == OrderStatus.PartiallyFilled )
                        {
                            var asset = this.cramos.getAsset(order.Symbol);
                            if (asset != null)
                            {
                                var reserveID = order.ClientOrderId != null && order.ClientOrderId != "" ? long.Parse(order.ClientOrderId) : 0;
                                orders.Add(this.fromBIFOrder(asset, reserveID, order));
                            }
                        }
                    }
                }*/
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

        async private Task handleOrderUpdate(BinanceStreamOrderUpdate rawOrder)
        {

            Log.file("bifordersspot.log", cramos.getAccount() + "> " + JsonConvert.SerializeObject(rawOrder));

            //   Log.console("Received orderupdate");

            if (rawOrder == null)
                return;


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

            if (rawOrder.Status == OrderStatus.New || rawOrder.Status == OrderStatus.PartiallyFilled)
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

                var orderUpdate = new OrderUpdate(GuidHelper.ToGuid(rawOrder.Id), rawOrder.CreateTime, asset.id, cramos.getAccount())
                {
                    id = localID,
                    rid = GuidHelper.ToGuid(rawOrder.Id),
                    // averageprice = rawOrder.QuoteQuantityFilled,
                    filledsize = (rawOrder.Side == OrderSide.Buy ? 1 : -1) * rawOrder.QuantityFilled, // basequantity is full cummulative
                    price = rawOrder.LastPriceFilled,
                    size = rawOrder.Quantity,
                    remainingsize = rawOrder.Quantity - rawOrder.QuantityFilled,
                    ordertype = (int)(rawOrder.Type == SpotOrderType.Market ? ExchangeOrder.TYPE.MARKET : ExchangeOrder.TYPE.LIMIT),
                    state = (int)state,
                    side = (int)(rawOrder.Side == OrderSide.Buy ? ExchangeOrder.DIRECTION.LONG : ExchangeOrder.DIRECTION.SHORT),
                    sl = null,
                    tp = null
                };

                Log.info("TEST", JsonConvert.SerializeObject(rawOrder));

                this.cramos.mod<Relay>().dispatchOrderUpdate(orderUpdate);

            }
            else
                Log.debug("bif", "Received update for which no asset was found");


        }

        async public override Task<int?> subscribeToOrderUpdates()
        {
            //TODO
            /*
            var result = await this.socket().UsdFuturesApi.SubscribeToUserDataUpdatesAsync("BIF", x => handleOrderUpdate(x?.Data), null, null, null);

            if (result.Success == false)
                return null;

            Log.info("bif", "Succesfully subscribed order channel over account (" + cramos.getAccount() + ")");

            return result.Data.Id;*/
            return null;
        }

        async public override Task<ExchangeOrder> placeOrderFor(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null)
        {
            if (pType == ExchangeOrder.TYPE.LIMIT || pType == ExchangeOrder.TYPE.MARKET)
                return await this.placeOrder(pAsset, pDirection, pType, pPrice, pSize, pOptions, pImmediateTP, pImmediateSL);
            else
                return await this.placeTriggerOrder(pAsset, pDirection, pType, pPrice, pSize, pTrailingStop, pOptions);
        }

        async public Task<ExchangeOrder> placeOrder(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null)
        {
            /*
                        var type = pType == ExchangeOrder.TYPE.LIMIT ? SpotOrderType.Limit : SpotOrderType.Market;
                        var side = pDirection.Equals(ExchangeOrder.DIRECTION.LONG) ? OrderSide.Buy : OrderSide.Sell;
                        var immediate = type == SpotOrderType.Market;
                        var price = immediate ? null : (decimal?)pPrice;

                        var postOnly = type == SpotOrderType.Limit;
                        var reduceOnly = pOptions.HasFlag(ExchangeOrder.FLAGS.REDUCE_ONLY);
                        var reservedID = Utils.getLongUniqueID();
                        var callResult = await client().UsdFuturesApi.Trading.PlaceOrderAsync(pAsset.symbol, side, type, null, pSize, reservedID.ToString(), price, immediate? TimeInForce.ImmediateOrCancel : TimeInForce.GoodTillCanceled, pImmediateSL);

                        Log.debug("EXCHANGE", "Placing (" + type.ToString() + ") order for (" + pAsset.fqsymbol + ") for side (" + side + ") with type (limit), size (" + pSize + ") at price (" + pPrice + ") on account (" + cramos.getAccount() + ")");

                        if (callResult.Success == false)
                        {
                            Log.breach("Couldn't order (" + pAsset.fqsymbol + ") with error (" + callResult.Error.Message.ToString() + ") from bybit");
                            return null;
                        }

                        return fromBIFOrder(pAsset, reservedID, callResult.Data);*/
            return null;
        }

        private ExchangeOrder fromBIFOrder(Asset pAsset, long pReservedID, BinanceOrderBase pOrder)
        {

            var order = new ExchangeOrder()
            {
                id = pReservedID,
                updated = Cramos.Now(),
                account = cramos.getAccount(),
                asset = pAsset.id,
                rid = GuidHelper.ToGuid(pOrder.Id),
                size = pOrder.Quantity,
                price = pOrder.Type == SpotOrderType.Market ? null : pOrder.Price,
                direction = pOrder.Side == OrderSide.Buy ? (int)ExchangeOrder.DIRECTION.LONG : (int)ExchangeOrder.DIRECTION.SHORT,
                tp = null, //pOrder.stop == 0 ? null : pOrder.TakeProfit,
                sl = pOrder.StopPrice // pOrder.StopLoss == 0 ? null : pOrder.StopLoss

            };

            /*      if (pOrder.ReduceOnly)
                      order.flags = (long)(order.getFlags() | ExchangeOrder.FLAGS.REDUCE_ONLY);
            */
            /*  if (pOrder.i)
                  order.flags = (long) (order.getFlags() | ExchangeOrder.FLAGS.IOC);*/

            if (pOrder.Type == SpotOrderType.Market)
                order.type = (int)ExchangeOrder.TYPE.MARKET;

            if (pOrder.Type == SpotOrderType.Limit)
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

        private bool handleOrderError(CryptoExchange.Net.Objects.WebCallResult<BinancePlacedOrder> pResult, Position pPosition)
        {
            Log.breach("Had order error (" + (pResult.Error?.Message ?? "empty") + ") with position (" + Utils.Unpack(pPosition.asset) + ")");

            return true;
        }

        async override public Task<bool> cancelAllOrders(string pSymbol = null)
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
                var callResult = await client().UsdFuturesApi.Trading.CancelAllOrdersAsync(pSymbol);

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

            var result = await this.client().UsdFuturesApi.ExchangeData.GetServerTimeAsync();

            if (result.Success == false)
            {
                Log.breach("Error getting server time on bif");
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
                Log.breach("Couldn't fetch positions on bif");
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


        async public override Task<bool> close()
        {
            if (this._socket != null)
                this._socket.UnsubscribeAllAsync();

            //this.cramos.mod<Tardis>().stopStream(this);

            return true;
        }


        public BinanceRestClient client()
        {
            if (this._client != null)
                return this._client;

            var account = this.cramos.config.getAccountKeys("BIF");

            Log.info("FTX", "Using bif account (" + account.account + ") on restapi");

            if (account.endpoint.ToLower().Contains("test"))
                BinanceApiAddresses.Default = BinanceApiAddresses.TestNet;

            this._client = new BinanceRestClient(o =>
            {
                //UsdPerpetualApiOptions = new RestApiClientOptions() { BaseAddress = accInfo.endpoint },
                o.ApiCredentials = new ApiCredentials(account.key, account.secret);
            }                
            );

            return _client;
        }

        protected BinanceSocketClient socket()
        {
            if (this._socket != null)
                return this._socket;

            var account = this.cramos.config.getAccountKeys("BIF");

            Log.info("BIF", "Using Binance Spot account (" + account.account + ") on websocket");

            if (account.endpoint.ToLower().Contains("test"))
                BinanceApiAddresses.Default = BinanceApiAddresses.TestNet;

            this._socket = new BinanceSocketClient(x =>
            {
                x.ApiCredentials = new ApiCredentials(account.key, account.secret);


                //                BlvtStreamAddress = "wss://testnet.binance.vision/ws",
                //    SubaccountName = account.account,
                /*rec = true,
                ReconnectInterval = new TimeSpan(0, 0, 1),*/
                //MaxReconnectTries = 60,
/*
                LogWriters = new List<Microsoft.Extensions.Logging.ILogger>() {
                    this.cramos.mod<Logger>(),
                    this 
                }*/                
            });

            return this._socket;
        }



        void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {

            if (exception != null)
            {
                Log.breach("Binance Spot error have exception (" + (exception != null ? "Y" : "N") + "), with text: " + formatter(state, exception));
                Counters.get().ExchangeConnError++;
                this.cramos.mod<Cluster>().requestTradingSuspension(null, "Exchange connection reset", 10);
            }
            else
                Log.info("bif", formatter(state, exception));
        }

        bool ILogger.IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        IDisposable ILogger.BeginScope<TState>(TState state)
        {
            return null;
        }

        public override async Task<bool> cancelAllOrders()
        {
            foreach (var asset in this.cramos.getAssets().getSelected())
                if (asset.getExchangeClient() == this)
                    await this.cancelAllOrders(asset.symbol);

            return true;
        }

        public override string getTardisName()
        {
            return "binance-futures";
        }

    }
}
