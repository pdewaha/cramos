using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.CommonObjects;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Sockets;
using FTX.Net;
using FTX.Net.Clients;
using FTX.Net.Enums;
//using FTX.Net.Clients;
//using FTX.Net.Enums;
using FTX.Net.Objects;
using FTX.Net.Objects.Models;
using FTX.Net.Objects.Models.Socket;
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

namespace Cramos
{


    /***
     * 
     * Particularity, TakeProft & StopLoss etc, need signed size (-1, 1)
     */
    public class FTXExchangeClient : ExchangeClient, ILogger
    {
        private const string IGNORE_COOKIE = "IGNORE";

        public static int socketCount;
        public string keyIdentifier;

        private Dictionary<string, FTXClient> clients;
        private Dictionary<string, FTXSocketClient> sockets;

        private FTXTradeIntegrator integrator;
        private Dictionary<long, UpdateSubscription> subscriptions;
        private Dictionary<long, UpdateSubscription> obSubscriptions;
        private ExchangeQueue eq;


        public FTXExchangeClient(Cramos pCramos) : base(pCramos)
        {
            this.clients = new Dictionary<string, FTXClient>();
            this.sockets = new Dictionary<string, FTXSocketClient>();
            this.integrator = new FTXTradeIntegrator();
            this.subscriptions = new Dictionary<long, UpdateSubscription>();
            this.obSubscriptions = new Dictionary<long, UpdateSubscription>();
            this.keyIdentifier = Settings.DEFAULT_ACCOUNT_KEY;
            this.eq = new ExchangeQueue(this);
            this.eq.start().GetAwaiter().GetResult();
        }

        async public override Task<bool> sellAllPositions(string pAsset = null)
        {

            var result = await this.client().TradeApi.Account.GetPositionsAsync();
            if (result == null || result.Success == false)
            {
                Log.error("EXCHANGE", "Couldn't get positions for account (" + this.keyIdentifier + ")");
                return false;
            }

            var positions = result.Data.Where(x => x.Quantity > 0);

            Log.info("EXCHANGE", "(" + positions.Count() + ") positions to sell to reset account");

            foreach (var position in positions)
            {
                if (position.Cost == 0)
                    continue;

                if (pAsset != null && position.Future != pAsset)
                    continue;

                var callResult = await this.client().TradeApi.Trading.PlaceOrderAsync(position.Future, position.Side == OrderSide.Sell ? OrderSide.Buy : OrderSide.Sell, OrderType.Market, position.Quantity, null, null, null, null, IGNORE_COOKIE + Cramos.RealNow().ToUnixTimeMilliseconds());

                if (callResult.Success == false)
                    Log.error("ORDER", "Couldn't sell all position during SellAll (" + position.Future + ") with error (" + callResult.Error.Message.ToString() + ")");
            }


            return true;
        }
        async public override Task<ExchangeOrder> modifyOrder(ExchangeOrder pOrder, decimal? pPrice_OR_Trailing, decimal? pSize)
        {
            var type = pOrder.getType();
            var asset = this.cramos.getAsset(pOrder.asset);

            if (pPrice_OR_Trailing.HasValue == false && pSize.HasValue == false)
            {
                Log.warning("FTXE", "Modification on order (" + pOrder.rid + ") requested, but no changes, returning original");
                return pOrder;
            }

            if (type == ExchangeOrder.TYPE.STOPLOSS || type == ExchangeOrder.TYPE.TAKEPROFIT)
            {
                var result = await this.client(this.keyIdentifier).TradeApi.Trading.ModifyTriggerOrderAsync(pOrder.rid.ToLong(), pSize, pPrice_OR_Trailing);


                if (result.Success == false)
                {
                    Log.error("FTXE", "Exchange error with feedback (" + result.Error.Message.ToString() + ")");
                    return null;
                }

                return this.fromFTXOrder(asset, pOrder.id, result.Data);
            }


            if (type == ExchangeOrder.TYPE.MOVING_STOPLOSS)
            {
                var result = await this.client(this.keyIdentifier).TradeApi.Trading.ModifyTriggerOrderAsync(pOrder.rid.ToLong(), pSize, null, null, pPrice_OR_Trailing);

                if (result.Success == false)
                {
                    Log.error("FTXE", "Exchange error with feedback (" + result.Error.Message.ToString() + ")");
                    return null;
                }

                return this.fromFTXOrder(asset, pOrder.id, result.Data);
            }

            if (type == ExchangeOrder.TYPE.LIMIT || type == ExchangeOrder.TYPE.MARKET)
            {
                var result = await this.client(this.keyIdentifier).TradeApi.Trading.ModifyOrderAsync(pOrder.rid.ToLong(), pPrice_OR_Trailing, pSize);

                if (result.Success == false)
                {
                    Log.error("FTXE", "Exchange error with feedback (" + result.Error.ToString() + ")");
                    return null;
                }


                return this.fromFTXOrder(asset, pOrder.id, result.Data);
            }

            return null;
        }

        async public override Task<bool> cancelOrder(string pSymbol, Guid pRID)
        {
            var result = await this.client(this.keyIdentifier).TradeApi.Trading.CancelOrderAsync(pRID.ToLong());

            if (result.Success == false)
                result = await this.client(this.keyIdentifier).TradeApi.Trading.CancelTriggerOrderAsync(pRID.ToLong());

            return result.Success;
        }

        async public Task<IEnumerable<FTXSymbol>> symbols(string pIdentifier = null)
        {
            var result = await this.client(pIdentifier).TradeApi.ExchangeData.GetSymbolsAsync();
            return result.Data;
        }

        public override void setAccountIdentifer(string pIdentifier)
        {
            this.keyIdentifier = pIdentifier;
        }

        async public override Task<bool> close()
        {
            foreach (var socket in this.sockets.Values)
                await socket.UnsubscribeAllAsync();

            return true;
        }

        /*
        async override public Task<bool> getOpenOrders()
        {
            var result = await this.client.GetOrdersAsync();
            return true;
        }
        */
        async override public Task<decimal> getAvailableBalance()
        {
            var result = await this.client().TradeApi.CommonFuturesClient.GetBalancesAsync();

            if (result.Success == false)
            {
                Log.error("FTX", "Error loading balance (" + result.Error.Message + ")");
                return 0;
            }


            return 0;
        }

        private bool doesQualify(FTXSymbol pSymbol)
        {
            if (pSymbol.Enabled && pSymbol.Type == SymbolType.Future && pSymbol.Name.ToLower().Contains("-perp"))
                return true;

            return pSymbol.Enabled && pSymbol.Type == SymbolType.Spot;
        }

        async override public Task<List<Asset>> fetchAssets(Assets pAssets)
        {

            //var result = await this.client.TradeApi.CommonFuturesClient.GetSymbolsAsync();
            var result = await this.client().TradeApi.ExchangeData.GetSymbolsAsync();

            if (result.Success == false)
            {
                Log.error("FTX", "Error loading symbols");
                return null;
            }

            var assets = new List<Asset>();

            foreach (var item in result.Data)
            {
                var a = pAssets.get(item.Name);

                /*if (item.Name != "FB/USD")
                    continue;*/

                if (a != null && pAssets.getPolicy().isMatch(a) == false)
                    continue;

                try
                {

                    //    Log.console(item.Type.ToString());

                    if (doesQualify(item))
                    {
                        Log.debug("FTX", "Fetching history data for (" + item.Name + ")");

                        var history = await this.getHistory(item.Name, Candles.RES.I_1d, null);

                        assets.Add(new Asset(item.Name)
                        {
                            //price = (double)item.LastPrice,
                            state = (int)Asset.STATE.DISABLED,
                            position = null,
                            symbol = item.Name,
                            coin = extractCoin(item.Name),
                            name = item.Name,
                            exchange = (int)ExchangeClient.EXCHANGE.FTX,
                            minimum = history?.Min(x => x.OpenTime.AddDays(1)),
                            maximum = history?.Max(x => x.OpenTime),
                            priceresolution = item.PriceStep,
                            sizeresolution = item.QuantityStep,
                            type = (int)(item.Type == SymbolType.Future ? Asset.TYPE.FUTURE : Asset.TYPE.SPOT)
                        });
                    }
                }
                catch (Exception e)
                {
                    Log.error("EXCHANGE", "Error during synching (" + e.Message + ")");
                }
            }
            return assets;
        }
        private string extractCoin(string pInput)
        {
            if (pInput.Contains("/"))
                return pInput.Split("/").FirstOrDefault();

            if (pInput.Contains("-"))
                return pInput.Split("-").FirstOrDefault();

            return pInput;
        }


        async override public Task<Account> getAccountInformation()
        {
            // this.client.Ping();
            var result = await this.client().TradeApi.Account.GetAccountInfoAsync();

            if (result.Success == false)
                return null;

            return new Account()
            {
                budget = result.Data.Collateral,
                free = result.Data.FreeCollateral,
                makerfee = result.Data.MakerFee,
                takerfee = result.Data.TakerFee,
                maxleverage = result.Data.Leverage
            };
        }

        async override public Task ping()
        {
            //this.client.ClientOptionPing();
        }

        async override public Task speedTest()
        {
            var result = await this.client().TradeApi.CommonFuturesClient.GetTickerAsync("BTC-PERP");
        }

        async override public Task<List<ExchangeOrder>> getOpenOrders(string pSymbol = null, string pAccountIdentifier = null)
        {

            var orders = new List<ExchangeOrder>();
            var triggerResult = await this.client(pAccountIdentifier ?? this.keyIdentifier).TradeApi.Trading.GetOpenTriggerOrdersAsync();
            if (triggerResult.Success)
            {
                foreach (var order in triggerResult.Data)
                {
                    var asset = this.cramos.getAsset(order.Future);
                    if (asset != null)
                        orders.Add(this.fromFTXOrder(asset, Guid.Empty, order));
                }
            }

            var openResult = await this.client(pAccountIdentifier ?? this.keyIdentifier).TradeApi.Trading.GetOpenOrdersAsync();
            if (openResult.Success)
            {
                foreach (var order in triggerResult.Data)
                {
                    var asset = this.cramos.getAsset(order.Future);
                    if (asset != null)
                        orders.Add(this.fromFTXOrder(asset, Guid.Empty, order));
                }
            }

            return orders;
        }

        async public override Task<bool> unsubscribeOrderUpdates(string pAccountIdentifier, int pSubscriptionId)
        {

            await this.socket(pAccountIdentifier).UnsubscribeAsync(pSubscriptionId);

            return true;
        }
        // We won't get trigger updates throught this channel, btw
        async public override Task<int?> subscribeToOrderUpdates(string pAccountIdentifier)
        {

            var result = await this.socket(pAccountIdentifier).Streams.SubscribeToOrderUpdatesAsync(async data =>
            {
                Log.file("ftxorders.log", pAccountIdentifier + "> " + JsonConvert.SerializeObject(data));

                if (data == null || data.Data == null)
                    return;

                if (data.Data.ClientOrderId != null && data.Data.ClientOrderId.StartsWith(IGNORE_COOKIE))
                {
                    Log.info("FTXE", "Ignoring asset update by clientId magic cookie");
                    return;
                }

                var state = ExchangeOrder.STATE.NEW;

                if (data.Data.Status == OrderStatus.Closed)
                    state = ExchangeOrder.STATE.CLOSED;

                if (data.Data.Status == OrderStatus.Open)
                    state = ExchangeOrder.STATE.OPEN;

                if (data.Data.Status == OrderStatus.Closed && data.Data.QuantityFilled == 0m)
                    state = ExchangeOrder.STATE.CANCELED;

                // Counters.get().OrderUpdates++;
                //this.cramos.mod<Counter>().Input("OrderUpdates");

                //Log.debug("FTX", "Received orderupdate "+JsonConvert.SerializeObject(data));

                // rid vs id
                var asset = this.cramos.getAssets().get(data.Data.Symbol, ExchangeClient.EXCHANGE.FTX);

                if (asset != null)
                {


                    var orderUpdate = new OrderUpdate(data.Data.Id.ToGuid(), data.Data.CreateTime, asset.id, pAccountIdentifier)
                    {
                        averageprice = data.Data.AverageFillPrice,
                        filledsize = (data.Data.Side == OrderSide.Buy ? 1 : -1) * data.Data.QuantityFilled,
                        price = data.Data.Price,
                        size = data.Data.Quantity,
                        remainingsize = data.Data.QuantityRemaining,
                        type = (int)(data.Data.Type == OrderType.Market ? ExchangeOrder.TYPE.MARKET : ExchangeOrder.TYPE.LIMIT),
                        state = (int)state,
                        side = (int)(data.Data.Side == OrderSide.Buy ? ExchangeOrder.DIRECTION.BUY : ExchangeOrder.DIRECTION.SELL)
                    };


                    this.eq.ingest(new ExchangeQueue.EQItem() { asset = asset, order = orderUpdate });
                }
                else
                    Log.debug("FTX", "Received update for which no asset was found");


            });

            if (result.Success == false)
                return null;

            Log.info("FTXEchange", "Succesfully subscribed order channel over account (" + pAccountIdentifier + ")");

            return result.Data.Id;
        }

        async public override Task<ExchangeOrder> placeOrderFor(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY)
        {
            if (pType == ExchangeOrder.TYPE.LIMIT || pType == ExchangeOrder.TYPE.MARKET)
                return await this.placeOrder(pAsset, pDirection, pType, pPrice, pSize, pOptions);
            else
                return await this.placeTriggerOrder(pAsset, pDirection, pType, pPrice, pSize, pTrailingStop, pOptions);
        }

        async public Task<ExchangeOrder> placeOrder(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY)
        {

            var type = pType == ExchangeOrder.TYPE.LIMIT ? OrderType.Limit : OrderType.Market;
            var side = pDirection.Equals(ExchangeOrder.DIRECTION.BUY) ? OrderSide.Buy : OrderSide.Sell;
            var immediate = type == OrderType.Market;
            var price = immediate ? null : (decimal?)pPrice;

            var postOnly = type == OrderType.Limit;
            var reduceOnly = pOptions.HasFlag(ExchangeOrder.FLAGS.REDUCE_ONLY);
            var reservedID = GuidHelper.Sequential();
            var callResult = await client().TradeApi.Trading.PlaceOrderAsync(pAsset.symbol, side, type, pSize, price, reduceOnly, immediate, postOnly, reservedID.ToString());

            Log.debug("EXCHANGE", "Placing (" + type.ToString() + ") order for (" + pAsset.symbol + ") for side (" + side + ") with type (limit), size (" + pSize + ") at price (" + pPrice + ") on subaccount (" + this.keyIdentifier + ")");

            if (callResult.Success == false)
            {
                Log.error("ORDER", "Couldn't order (" + pAsset.symbol + ") with error (" + callResult.Error.Message.ToString() + ") on account (" + this.keyIdentifier + ")");
                return null;
            }

            return fromFTXOrder(pAsset, reservedID, callResult.Data);
        }


        async public Task<ExchangeOrder> placeTriggerOrder(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pLimitPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY)
        {
            /*
            var side = pDirection.Equals(Position.DIRECTION.SHORT) ? OrderSide.Buy : OrderSide.Sell;
            var type = pType.Equals(ExchangeOrder.TYPE.STOPLOSS) ? TriggerOrderType.Stop : TriggerOrderType.TakeProfit;
            */
            var side = pDirection.Equals(ExchangeOrder.DIRECTION.BUY) ? OrderSide.Buy : OrderSide.Sell;

            TriggerOrderType? type = null;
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
                Log.error("FTX", "Couldn't place order, as no final type reached");
                return null;
            }

            Log.info("EXCHANGE", "Placing trigger order for (" + pAsset.symbol + ") for side (" + side + ") with type (" + type + "), size (" + pSize + ") at price (" + pLimitPrice + ") or trailvalue (" + trailValue + ")");

            var reservedID = GuidHelper.Sequential();

            //var callResult = await client.TradeApi.Trading.PlaceOrderAsync(pSymbol, side, type, (decimal)pSize, true, null, (decimal)pPrice);
            var callResult = await client().TradeApi.Trading.PlaceTriggerOrderAsync(pAsset.symbol, side, type.Value, (decimal)pSize, reduceOnly, null, pLimitPrice.HasValue ? pLimitPrice : null, null, trailValue);

            if (callResult.Success == false)
            {
                Log.error("ORDER", "Couldn't make trigger order (" + pAsset.symbol + ") at price (" + pAsset.price + ") of type (" + type.ToString() + ") at price (" + (pLimitPrice.HasValue ? pLimitPrice.Value.ToString() : "none") + ") with trailstop (" + (trailValue.HasValue ? trailValue.Value.ToString() : "none") + ") with error (" + callResult.Error.Message.ToString() + ")");
                return null;
            }

            return this.fromFTXOrder(pAsset, reservedID, callResult.Data);
        }

        private ExchangeOrder fromFTXOrder(Asset pAsset, Guid pReservedID, FTXOrderBase pOrder)
        {

            var order = new ExchangeOrder()
            {
                id = pReservedID,
                updated = Cramos.Now(),
                account = this.keyIdentifier,
                asset = pAsset.id,
                rid = pOrder.Id.ToGuid(),
                size = pOrder.Quantity,
                price = pOrder.Price,
                direction = pOrder.Side == OrderSide.Buy ? (int)ExchangeOrder.DIRECTION.BUY : (int)ExchangeOrder.DIRECTION.SELL

            };

            if (pOrder.ReduceOnly)
                order.flags = (long)(order.getFlags() | ExchangeOrder.FLAGS.REDUCE_ONLY);

            /*  if (pOrder.i)
                  order.flags = (long) (order.getFlags() | ExchangeOrder.FLAGS.IOC);*/



            if (pOrder.Type == OrderType.Market)
                order.type = (int)ExchangeOrder.TYPE.MARKET;

            if (pOrder.Type == OrderType.Limit)
                order.type = (int)ExchangeOrder.TYPE.LIMIT;

            return order;
        }

        private ExchangeOrder fromFTXOrder(Asset pAsset, Guid pReservedID, FTXTriggerOrder pOrder)
        {

            var order = this.fromFTXOrder(pAsset, pReservedID, pOrder as FTXOrderBase);

            order.price = pOrder.TriggerPrice;

            //trailingstop = pTrailingStop,

            if (pOrder.TriggerType == TriggerOrderType.Stop)
                order.type = (int)ExchangeOrder.TYPE.STOPLOSS;

            if (pOrder.TriggerType == TriggerOrderType.TrailingStop)
                order.type = (int)ExchangeOrder.TYPE.MOVING_STOPLOSS;

            if (pOrder.TriggerType == TriggerOrderType.TakeProfit)
                order.type = (int)ExchangeOrder.TYPE.TAKEPROFIT;

            if (pOrder.Status == TriggerOrderStatus.Open)
                order.state = (int)ExchangeOrder.STATE.OPEN;

            if (pOrder.Status == TriggerOrderStatus.Canceled)
                order.state = (int)ExchangeOrder.STATE.CANCELED;

            order.trailingstop = pOrder.TrailValue.HasValue ? Math.Abs(pOrder.TrailValue.Value) : null;

            return order;
        }

        private ExchangeOrder fromFTXOrder(Asset pAsset, Guid pReservedID, FTXOrder pOrder)
        {
            var order = this.fromFTXOrder(pAsset, pReservedID, pOrder as FTXOrderBase);

            return order;
        }
        private bool handleOrderError(CryptoExchange.Net.Objects.WebCallResult<FTXOrder> pResult, Position pPosition)
        {
            Log.error("EXCHANGE", "Had order error (" + (pResult.Error?.Message ?? "empty") + ") with position (" + pPosition.asset + ")");

            return true;
        }

        async override public Task<bool> cancelAllOrders(string pSymbol)
        {
            var callResult = await client().TradeApi.Trading.CancelAllOrdersAsync(pSymbol);

            if (callResult.Success == false)
                return false;

            Log.trace("ORDER", "Wiped all orders for (" + pSymbol + ")");


            var result = await client().TradeApi.Trading.GetOpenTriggerOrdersAsync(pSymbol);

            if (result.Success == false)
                return false;


            if (result.Data.Count() > 0)
            {
                foreach (var torder in result.Data)
                {
                    await client().TradeApi.Trading.CancelTriggerOrderAsync(torder.Id);
                }
            }

            Log.trace("ORDER", "Wiped all trigger orders for (" + pSymbol + ")");

            return true;
        }

        async override public Task<bool> cancelAllOrders()
        {
            var callResult = await client().TradeApi.Trading.CancelAllOrdersAsync();

            if (callResult.Success)
            {
                Log.trace("ORDER", "Wiped all orders");
                return false;
            }

            return true;
        }

        public FTXTradeIntegrator getIntegrator()
        {
            return this.integrator;
        }

        public FTXClient client(string pIdentifier = null)
        {
            var identifier = pIdentifier ?? this.keyIdentifier;

            if (this.clients.ContainsKey(identifier))
                return this.clients[identifier];

            var account = this.cramos.config.getAccountKeys(identifier);

            Log.info("FTX", "Using FTX account (" + account.account + ") on restapi");

            this.clients.Add(identifier, new FTXClient(new FTXClientOptions()
            {
                // Specify options for the client
                ApiCredentials = new ApiCredentials(account.key, account.secret),
                SubaccountName = account.account
            }));

            return clients[identifier];
        }

        private FTXSocketClient socket(string pIdentifier = null)
        {

            var identifier = pIdentifier ?? this.keyIdentifier;

            if (this.sockets.ContainsKey(identifier))
                return this.sockets[identifier];

            var account = this.cramos.config.getAccountKeys(identifier);

            Log.info("FTX", "Using FTX account (" + account.account + ") on websocket");

            this.sockets.Add(identifier, new FTXSocketClient(new FTXSocketClientOptions()
            {
                // Specify options for the client
                ApiCredentials = new ApiCredentials(account.key, account.secret),
                SubaccountName = account.account,
                AutoReconnect = true,
                ReconnectInterval = new TimeSpan(0, 0, 1),
         //       MaxReconnectTries = 60,
                LogWriters = new List<Microsoft.Extensions.Logging.ILogger>() {
                    this.cramos.mod<Logger>(),
                    this
                }

            }));

            return this.sockets[identifier];
        }

        async public Task<List<FTXKline>> getHistory(string pSymbol, Candles.RES pResolution, DateTimeOffset? pStartTime)
        {
            var kline = (KlineInterval)((int)pResolution);
            var starttime = pStartTime;

            var size = History.getSizeFor(pResolution, Cramos.HISTORY_POLICY.STORAGE);
            starttime = starttime ?? Cramos.Now().AddSeconds(-((int)pResolution) * size);

            Log.debug("MARKET", "Fetching for (" + pSymbol + ") market data over resolution (" + pResolution.ToString() + ") from start (" + (pStartTime.HasValue ? pStartTime.ToString() : "ALL") + ") set to (" + starttime.ToString() + ")");

            //            var client = getClient();

            var data = await client().TradeApi.ExchangeData.GetKlinesAsync(pSymbol, kline, pStartTime.HasValue ? pStartTime.Value.DateTime : null);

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

        }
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

        async public override Task<bool> subscribe(Asset pAsset/*, Action<TradeUpdate> pCB*/)
        {

            Log.info("FTX", "Subscribing to asset (" + pAsset.symbol + ") trade updates");


            if (await this.subscribeToOrderBook(pAsset) == false)
                return false;

            if (await this.subscribeTradeStream(pAsset/*, pCB*/) == false)
            {
                await this.unsubscribe(pAsset);
                return false;
            }

            return true;
        }
        async private Task<bool> subscribeTradeStream(Asset pAsset/*, Action<TradeUpdate> pCB*/)
        {

            Log.debug("FTX", "Subscribing tradestream (" + pAsset.symbol + ")");

            var subscribeResult = await socket().Streams.SubscribeToTradeUpdatesAsync(pAsset.symbol, async data =>
            {
                if (data.Data != null)
                {
                    foreach (var item in data.Data)
                    {
                        var trade = this.integrator.generateTradeFrom(pAsset.id, item);
                        this.registerLatency(trade.datetime, (Cramos.Now() - trade.datetime).TotalMilliseconds);
                        this.eq.ingest(new ExchangeQueue.EQItem() { trade = trade, asset = pAsset });
                    }
                }
            });

            if (subscribeResult == null || subscribeResult.Error != null)
                return false;

            this.subscriptions[pAsset.id] = subscribeResult.Data;

            return true;
        }

        async private Task<bool> subscribeToOrderBook(Asset pAsset/*, Action<OBTracker> pOBCB*/)
        {
            Log.debug("FTX", "Subscribing Orderbook (" + pAsset.symbol + ")");

            var obResult = await socket().Streams.SubscribeToOrderBookUpdatesAsync(pAsset.symbol, async data =>
            {
                if (data.Data != null)
                {
                    this.eq.ingest(new ExchangeQueue.EQItem() { ob = this.fromOrderbookChange(data.Data), asset = pAsset });
                }
            });

            if (obResult == null || obResult.Error != null)
                return false;

            this.obSubscriptions[pAsset.id] = obResult.Data;

            return true;
        }

        private OBChange fromOrderbookChange(FTXStreamOrderBook pChange)
        {
            var result = new OBChange();

            result.full = (pChange.Action == "partial");

            result.asks = pChange.Asks.Select(x => ((double)x.Price, (double)x.Quantity)).ToArray();
            result.bids = pChange.Bids.Select(x => ((double)x.Price, (double)x.Quantity)).ToArray();
            result.checksum = pChange.Checksum;
            result.date = new DateTimeOffset(pChange.Timestamp);

            return result;
        }

        private static int errorProvoke;


        public override bool isOBValid(OBTracker pOB, long pCRC)
        {
            var bids = pOB.bids.OrderByDescending(x => x.Key).Select(x => FloatToFTX(x.Key) + ":" + FloatToFTX(x.Value)).ToArray();
            var asks = pOB.asks.OrderBy(x => x.Key).Select(x => FloatToFTX(x.Key) + ":" + FloatToFTX(x.Value)).ToArray();

            var elements = new List<string>();

            for (var i = 0; i < Math.Max(bids.Count(), asks.Count()); i++)
            {
                if (bids.Length > i && asks.Length > i)
                    elements.Add(bids[i] + ":" + asks[i]);
                else
                {
                    elements.Add((bids.Length > i ? bids[i] : "") + (asks.Length > i ? asks[i] : ""));
                }
            }

            var str = string.Join(":", elements);

            var crc32 = new Crc32();
            crc32.Update(Encoding.ASCII.GetBytes(str));
            var crc = crc32.Value;

            if (crc != pCRC)
            {
                return false;
            }

            return true;
        }
        private static string FloatToFTX(double pF)
        {
            var result = pF.ToString(CultureInfo.InvariantCulture).ToLower();

            return result.Contains(".") == false ? result + ".0" : result;
        }


        async public override Task<bool> unsubscribe(Asset pAsset)
        {

            if (this.subscriptions.ContainsKey(pAsset.id))
                await socket().UnsubscribeAsync(this.subscriptions[pAsset.id]);

            if (this.obSubscriptions.ContainsKey(pAsset.id))
                await socket().UnsubscribeAsync(this.obSubscriptions[pAsset.id]);

            /*            if (this.obs.ContainsKey(pAsset.id))
                            this.obs.Remove(pAsset.id);*/

            return true;
        }

        async public override Task<List<RawTrade>> fetchTrades(Asset pAsset, DateTimeOffset pStart, DateTimeOffset pFinish)
        {
            var result = new List<RawTrade>();

            try
            {
                var finishLine = pStart;
                var pointer = pFinish; //Utils.roundToDay(pFinish).AddDays(1).AddMilliseconds(-1);
                var span = -3600 * 24;
                long? lastID = null;

                do
                {
                    var begining = Utils.Max(pointer.AddSeconds(span).UtcDateTime, finishLine).Value;
                    var ending = pointer.UtcDateTime;
                    long? iterationLastID = null;

                    //Log.info("STORE", "Requesting trades (" + pAsset.symbol + ") start (" + begining + ") ending (" + ending + ")");

                    var data = await this.client().TradeApi.ExchangeData.GetTradeHistoryAsync(pAsset.symbol, begining.UtcDateTime, ending);

                    if (data == null || data.Data == null || data.Data.Count() == 0)
                    {
                        if (data?.Error?.Message != null)
                        {
                            Log.error("STORE", "Exchange error (" + data.Error.Message + ")");
                        }

                        break;
                    }

                    Log.info("STORE", "Received (" + data.Data.Count() + ") items for (" + pAsset.symbol + ") start (" + begining + ") ending (" + ending + ")");

                    foreach (var item in data.Data)
                    {
                        var trade = this.getIntegrator().generateTradeFrom(pAsset.id, item);

                        if (trade != null && trade.datetime >= finishLine)
                            result.Add(trade);

                        if (pointer > item.Timestamp)
                            pointer = item.Timestamp;

                        iterationLastID = iterationLastID.HasValue ? Math.Min(iterationLastID.Value, item.Id) : item.Id;
                    }

                    if (lastID.HasValue && iterationLastID.HasValue && lastID.Value == iterationLastID.Value)
                    {
                        Log.debug("STORE", "Determined cycling for (" + pAsset.symbol + "), breaking");
                        break;
                    }

                    lastID = iterationLastID;

                    // Log.debug("STORE", "New pointer now (" + (pointer.AddSeconds(span)) + ") for (" + pAsset.symbol + ")");

                } while (finishLine < pointer);

            }
            catch (Exception e)
            {
                Log.error("IMPORT", "Error during import for (" + pAsset.symbol + ") with (" + e.Message + ")", e);
                return null;
            }

            return result.OrderBy(x => x.id).ToList();
        }

        async public override Task<bool> setLeverage(double pLeverage)
        {

            var result = await this.client().TradeApi.Account.ChangeAccountLeverageAsync((decimal)pLeverage);

            if (result.Success == false)
            {
                Log.error("FTX", "Error settings leverage (" + pLeverage + ")");
                return false;
            }


            return true;
        }

        async public override Task<DateTimeOffset?> getServerTime()
        {

            var result = await this.client().TradeApi.ExchangeData.GetServerTimeAsync();

            if (result.Success == false)
            {
                Log.error("FTX", "Error getting server time");
                return null;
            }

            return new DateTimeOffset(result.Data);
        }

        public override string getSubAccount()
        {
            return this.keyIdentifier ?? Settings.DEFAULT_ACCOUNT_KEY;
        }

        void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {

            if (exception != null)
            {
                Log.error("FTXE", "FTX error have exception (" + (exception != null ? "Y" : "N") + "), with text: " + formatter(state, exception));
                Counters.get().ExchangeConnError++;
                this.cramos.mod<Cluster>().requestTradingSuspension(null, "Exchange connection reset", 10);
            }
            else
                Log.info("FTXE", formatter(state, exception));
        }

        bool ILogger.IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        IDisposable ILogger.BeginScope<TState>(TState state)
        {
            return null;
        }

        async public override Task<List<(string account, string symbol, Decimal size, Decimal cost)>> getOpenPositions()
        {

            var result = await this.client().TradeApi.Account.GetPositionsAsync();

            if (result.Success == false)
            {
                Log.error("FTXE", "Couldn't fetch positions");
                return null;
            }

            var m = new Matrix(20);

            var positions = result.Data.Where(x => x.Quantity > 0);

            foreach (var i in positions)
                m.add("Account", this.keyIdentifier);

            m.addFrom<FTXPosition, string>(positions, x => x);
            m.addFrom<FTXPosition, Decimal>(positions, x => ((double)x).R(4));
            //   m.printVertical(x => Log.debug("FTX-POS", x));

            return positions.Select(x => (this.keyIdentifier, x.Future, x.Quantity, x.Cost)).ToList();
        }

    }
}
