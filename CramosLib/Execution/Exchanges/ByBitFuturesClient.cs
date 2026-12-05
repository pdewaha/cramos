using Bybit.Net.Clients;
using Bybit.Net.Enums.V5;
using Bybit.Net.Enums;
using Bybit.Net.Objects;
using Bybit.Net.Objects.Models;
using Bybit.Net.Objects.Models.Derivatives;
using Bybit.Net.Objects.Models.V5;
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
using static Slapper.AutoMapper;
using CryptoExchange.Net.Objects.Sockets;
using System.Security.AccessControl;
using Bybit.Net.Interfaces.Clients.V5;
using static Bybit.Net.Enums.V5.OrderStatus;
using Cramos.Framework;

namespace Cramos
{ 
    /***
     * 
     * Particularity, TakeProft & StopLoss etc, need signed size (-1, 1)
     * Bybit linear => USD Perpertuals on bybit
     */

    public class ByBitFuturesClient : ByBitExchangeClient, ILogger
    {

        private const Category CATEGORY = Category.Linear;

        public override EXU.TYPE feeds => EXU.TYPE.MBP1 | EXU.TYPE.STATISTICS | EXU.TYPE.MOB | EXU.TYPE.TRADE;
        public override Asset.TYPE flags => Asset.TYPE.FUTURE;


        private MultiFileWriter _writer; 

        public ByBitFuturesClient(Cramos pCramos) : base(pCramos)
        {
            

        }
        public override void setDetailedLogging(string pCategory)
        {
            if (this.cramos.isTest())
                this._writer = new MultiFileWriter(this.cramos, "notebooks", "files", "strategies", pCategory, this.getName());
            else
                this._writer = new MultiFileWriter(this.cramos, "logs", "strategies", pCategory, this.getName());
        }


        async public override Task<bool> sellAllPositions(string pAsset = null)
        {
            var result = await this.client().V5Api.Trading.GetPositionsAsync(Category.Linear);
            if (result == null || result.Success == false)
            {
                Log.breach("Couldn't get positions for account (" + cramos.getAccount() + ") on bybit");
                return false;
            }

            var positions = result.Data.List.Where(x => x.Quantity > 0);

            Log.info("EXCHANGE", "(" + positions.Count() + ") positions to sell to reset account");

            foreach (var position in positions)
            {
               /* if (position.Cost == 0)
                    continue;*/

                if (pAsset != null && position.Symbol != pAsset)
                    continue;

                var callResult = await this.client().V5Api.Trading.PlaceOrderAsync(
                    Category.Linear,
                    position.Symbol, 
                    position.Side == PositionSide.Sell ? OrderSide.Buy : OrderSide.Sell, 
                    NewOrderType.Market, position.Quantity,
                    null,
                    false,
                    null,
                    null, 
                    null, 
                    null, 
                    null,
                    TimeInForce.ImmediateOrCancel,
                    null,
                    IGNORE_COOKIE + Cramos.RealNow().ToUnixTimeMilliseconds()                    
                    );


                if (callResult.Success == false)
                    Log.breach("Couldn't sell all position during SellAll (" + position.Symbol + ") with error (" + callResult.Error.Message.ToString() + ") on bybit");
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
            var result = await this.client().V5Api.Trading.CancelOrderAsync(CATEGORY, pSymbol, pRID.ToString());

            /*if (result.Success == false)
                result = await this.client(this.keyIdentifier).TradeApi.Trading.CancelTriggerOrderAsync(pRID);*/

            return result.Success;
        }
        /*
        async public Task<IEnumerable<BybitSymbol>> symbols()
        {
            var result = await this.client().UsdPerpetualApi.ExchangeData.GetSymbolsAsync();

            return result.Data;
        } 
        */

        private bool doesQualify(BybitLinearInverseSymbol pSymbol)
        {

            if ((pSymbol.Status == Bybit.Net.Enums.SymbolStatus.Trading && pSymbol.QuoteAsset.Contains("USD")) == false)
                return false;

            if (pSymbol.Name.StartsWith("100"))
                return false;

            if (pSymbol.Name.ToLower().Contains("test"))
                return false;

            if (pSymbol.PriceFilter.TickSize < 0.00000001m)
                return false;

            return pSymbol.QuoteAsset.EndsWith(Settings.STABLE_COIN);
                /*return true;

            return pSymbol.Enabled && pSymbol.Type == SymbolType.Spot;*/
        }

        async override public Task<List<Asset>> fetchAssets(Assets pAssets)
        {

            //var result = await this.client.TradeApi.CommonFuturesClient.GetSymbolsAsync();
            var result = await this.client().V5Api.ExchangeData.GetLinearInverseSymbolsAsync(CATEGORY);

            if (result.Success == false)
            {
                Log.breach("Error loading symbols on bybit");
                return null;
            }

//            var minimum = await this.cramos.mod<Relay>().getAPI().getExchanges(this.getTardisName());

            var assets = new List<Asset>();

            foreach (var item in result.Data.List)
            {
                var a = pAssets.get(item.Name, EXCHANGE.BBF);

                if (a != null && pAssets.getPolicy().isMatch(a) == false)
                    continue;

                try
                {
                    //    Log.console(item.Type.ToString());

                    if (doesQualify(item))
                    {
                        Log.debug("BYBIT", "Fetching history data for (" + item.Name + ")");

                        //var history = await this.getHistory(item.Name, Candles.RES.I_1d, null);
                        var res = await this.client().V5Api.Account.GetFeeRateAsync(CATEGORY, item.Name);
                        if (res.Success == false)
                            throw new Exception("Failed getting fees for asset (" + item.Name + ")");

                        var fees = res.Data.List.First();

                        assets.Add(new Asset(item.Name)
                        {
                            //price = (double)item.LastPrice,
                            flags = 0,
                            position = null,
                            symbol = item.Name,
                            coin = item.BaseAsset, //extractCoin(item.Name),
                            name = item.Name,
                            exchange = ExchangeClient.EXCHANGE.BBF.ToString(),
                         //   minimum = minimum!=null ? minimum.AvailableSince : null,
                         /*   maximum = history?.Max(x => x.OpenTime),*/
                            quoteprecision = item.PriceFilter.TickSize,
                            baseprecision = item.LotSizeFilter.QuantityStep, // e.g. DOT 0.1 increments can be bought.
                            priceprecision = item.PriceFilter.TickSize,
                            makerfee = fees.MakerFeeRate, 
                            takerfee = fees.TakerFeeRate,
                            quote = item.QuoteAsset,
                            type = (int)  Asset.TYPE.FUTURE, //SymbolType.Future ? Asset.TYPE.FUTURE : Asset.TYPE.SPOT)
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
            var result = await this.client().V5Api.Account.GetBalancesAsync(AccountType.Unified);

            if (result.Success == false)
                return null;

            var output = new List<Account>();

            //todo
            foreach (var account in result.Data.List)
            {
                output.Add(new Account(ExchangeClient.EXCHANGE.BBF, Settings.STABLE_COIN, this.cramos.getAccount())
                {
                    budget = account.TotalWalletBalance  ?? 0,
                    free = account.TotalAvailableBalance ?? 0,
                    updated = Cramos.Now(),
                    maxleverage = (decimal)this.cramos.mod<Config>().maxLeverage, //result.Data.Leverage
                    //makerfee = 0, //result.Data.MakerFee,
                    //takerfee = 0, //result.Data.TakerFee,
                });
            }

            return output;
        }

        async override public Task ping()
        {
            var result = await this.client().V5Api.ExchangeData.GetServerTimeAsync();
        }

        async override public Task speedTest()
        {
            var result = await this.client().V5Api.ExchangeData.GetServerTimeAsync();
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
                var openResult = await this.client().V5Api.Trading.GetOrdersAsync(CATEGORY, pSymbol);
                if (openResult.Success && openResult.Data!=null)
                {
                    foreach (var order in openResult.Data.List)
                    {
                        if (order.Status == Bybit.Net.Enums.V5.OrderStatus.New || order.Status == Bybit.Net.Enums.V5.OrderStatus.PartiallyFilled || order.Status == Bybit.Net.Enums.V5.OrderStatus.Created)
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

        async public override Task<bool> unsubscribeUpdates(int pSubscriptionId)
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

        private ExchangeOrder.STATE map(Bybit.Net.Enums.V5.OrderStatus pOS)
        {

            if (pOS == Bybit.Net.Enums.V5.OrderStatus.Cancelled || pOS == Bybit.Net.Enums.V5.OrderStatus.Deactivated || pOS == Bybit.Net.Enums.V5.OrderStatus.Rejected)
                return ExchangeOrder.STATE.CANCELED;

            if (pOS == Bybit.Net.Enums.V5.OrderStatus.Filled)
                return ExchangeOrder.STATE.FILLED;

            if (pOS == Bybit.Net.Enums.V5.OrderStatus.PartiallyFilled)
                return ExchangeOrder.STATE.PARTIALLYFILLED;

            return ExchangeOrder.STATE.CLOSED;
        }

        async public override Task<int?> subscribeToUpdates()
        {

            if (this._writer != null)
            {

                this._writer.allocate(typeof(BybitPositionUpdate), "positions");
                var pResult = await this.socket().V5PrivateApi.SubscribeToPositionUpdatesAsync(
                    (Action<CryptoExchange.Net.Objects.Sockets.DataEvent<IEnumerable<BybitPositionUpdate>>>)(async data =>
                    {
                        
                }));

                this._writer.allocate(typeof(BybitUserTradeUpdate), "executions");
                var eResult = await this.socket().V5PrivateApi.SubscribeToUserTradeUpdatesAsync(
                    (Action<CryptoExchange.Net.Objects.Sockets.DataEvent<IEnumerable<BybitUserTradeUpdate>>>)(async data =>
                    {
                }));
            }

            if (this._writer != null)
                this._writer.allocate(typeof(BybitOrderUpdate), "orders");

            var oResult = await this.socket().V5PrivateApi.SubscribeToOrderUpdatesAsync(
                (Action< CryptoExchange.Net.Objects.Sockets.DataEvent < IEnumerable<BybitOrderUpdate> > >)(async data =>
            {
         //       Log.file("bybitordersfutures.log", cramos.getAccount() + "> " + JsonConvert.SerializeObject(data));

             //   Log.console("Received orderupdate");

                if (data == null || data.Data == null)
                    return;

                foreach (var rawOrder in data.Data) 
                {

                    
                    var asset = this.cramos.getAssets().get(rawOrder.Symbol, ExchangeClient.EXCHANGE.BBF);

                    if (asset != null)
                    {
                        //                        var localID = rawOrder.ClientOrderId == "" ? Utils.getLongUniqueID() : long.Parse(rawOrder.ClientOrderId.Replace(IGNORE_COOKIE, ""));

                        if (this._writer != null)
                            this._writer.ingest(rawOrder);

                        var exchangeOrder = new ExchangeOrder()
                        {
                            id = rawOrder.OrderId,
                            account = cramos.getAccount(),
                            asset = asset.id,
                            created = rawOrder.CreateTime,
                            direction = (rawOrder.Side == OrderSide.Buy ? ExchangeOrder.DIRECTION.OPEN : ExchangeOrder.DIRECTION.CLOSE),
                            flags = (rawOrder.ReduceOnly??false) ? ExchangeOrder.FLAGS.REDUCE_ONLY : ExchangeOrder.FLAGS.EMPTY,
                            price = rawOrder.Price,
                            size = rawOrder.Quantity,
                            state = this.map(rawOrder.Status),
                            type = (rawOrder.OrderType == OrderType.Market ? ExchangeOrder.TYPE.MARKET : ExchangeOrder.TYPE.LIMIT),
                            updated = rawOrder.UpdateTime,
                            side = (rawOrder.PositionIdx == PositionIdx.BuyHedgeMode) ? ExchangeOrder.SIDE.LONG : ExchangeOrder.SIDE.SHORT
                            /*
                            fees = rawOrder.Fees,
                            remaining = rawOrder.QuantityRemaining,*/
                        };

                        var orderUpdate = new OrderUpdate(exchangeOrder, exchangeOrder.updated)
                        {
                            order = exchangeOrder,                                                      
                            filledsize = rawOrder.QuantityFilled, 
                            remainingsize = rawOrder.QuantityRemaining,
                            averageprice = rawOrder.AveragePrice,        
                            fees = rawOrder.ExecutedFee ?? 0,
                        };

                        this.cramos.mod<Relay>().dispatchOrderUpdate(orderUpdate);
 
                    }
                    else
                        Log.debug("BYBIT", "Received update for which no asset was found");

                }
            }));

            if (oResult.Success == false)
                return null;

            Log.info("BYBITchange", "Succesfully subscribed order channel over account (" + cramos.getAccount() + ")");

            return oResult.Data.Id;
        }

        async public override Task<bool> placeOrderFor(Asset pAsset, ExchangeOrder.SIDE pSide, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP=null, decimal? pImmediateSL=null, string pReservedID=null)
        {
            if (pType == ExchangeOrder.TYPE.LIMIT || pType == ExchangeOrder.TYPE.MARKET)
                return await this.placeOrder(pAsset, pDirection, pType, pPrice, pSize, pOptions, pImmediateTP, pImmediateSL, pReservedID);

            return false;
       /*     else
                return await this.placeTriggerOrder(pAsset, pDirection, pType, pPrice, pSize, pTrailingStop, pOptions);*/
        }

        public IBybitRestClientApiTrading trader()
        {
            return client().V5Api.Trading;
        }
 
        async public Task<bool> placeOrder(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null, string pRerservedID=null)
        {
            
            var type = pType == ExchangeOrder.TYPE.LIMIT ? NewOrderType.Limit : NewOrderType.Market;
            var side = pDirection.Equals(ExchangeOrder.DIRECTION.OPEN) ? OrderSide.Buy : OrderSide.Sell;
            var immediate = type == NewOrderType.Market;
            var price = immediate ? null : (decimal?)pPrice;

            var postOnly = type == NewOrderType.Limit;
            var reduceOnly = pOptions.HasFlag(ExchangeOrder.FLAGS.REDUCE_ONLY);
            var reservedID = pRerservedID;

            var callResult = await client().V5Api.Trading.PlaceOrderAsync(
                CATEGORY,
                pAsset.symbol,
                side,
                type,
                pSize,
                price,
                false, // leverage
                null,  // Trigger Direction
                null, // OrderFilter
                null, // triggerPrice
                null, // triggerBy
                null, // orderlv
                immediate ? TimeInForce.ImmediateOrCancel : TimeInForce.GoodTillCanceled,
                PositionIdx.OneWayMode,
                reservedID.ToString(),
                pImmediateTP != null ? OrderType.Limit : null, // TP Order type
                null,
                pImmediateTP, //pImmediateTP,                
                pImmediateSL != null ? OrderType.Limit : null,
                null,
                pImmediateSL, //pImmediateSL,
                pImmediateTP != null ? TriggerType.LastPrice : null,
                pImmediateSL != null ? TriggerType.LastPrice : null,                               
                reduceOnly,
                null, // Close on trigger
                true,
                StopLossTakeProfitMode.Partial,
                SelfMatchPreventionType.CancelTaker
                );
            // error during placement
            //slLimitPrice can not have a value when tpSlMode is empty
            //{Error response: [ServerError] 10001: tpOrderType can not have a value when tpSlMode is empty , 133 bytes received in 493ms}
            Log.debug("EXCHANGE", "Placing (" + type.ToString() + ") order for (" + pAsset.fqsymbol + ") for side (" + side + ") size (" + pSize + ") at price (" + pPrice + ") on account (" + cramos.getAccount() + ")");

            return callResult.Success;
            /*
            if (callResult.Success == false)
            {
                Log.breach("Couldn't order (" + pAsset.fqsymbol + ") with error (" + callResult.Error.Message.ToString() + ") from bybit");
                return null;
            }

            /*

            var order = new ExchangeOrder()
            {
                id = reservedID,
                updated = Cramos.Now(),
                account = cramos.getAccount(),
                asset = pAsset.id,                
                size = pSize,
                price = price,
                direction = (int) pDirection,
                tp = pImmediateTP, // pOrder.TakeProfit == 0 ? null : pOrder.TakeProfit,
                sl = pImmediateSL, //pOrder.StopLoss == 0 ? null : pOrder.StopLoss
                type = (int)pType
            };

            /*      if (pOrder.ReduceOnly)
                      order.flags = (long)(order.getFlags() | ExchangeOrder.FLAGS.REDUCE_ONLY);
            */
            /*  if (pOrder.i)
                  order.flags = (long) (order.getFlags() | ExchangeOrder.FLAGS.IOC);*/
            /*
            var rid = callResult.Data.OrderId; 
            order.rid = Guid.Empty;

            return order;*/
        }
        /*
        async public Task<ExchangeOrder> setStop(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pLimitPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY)
        {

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
    
        private ExchangeOrder fromBybitOrder(Asset pAsset, long pReservedID, BybitOrder pOrder)
        { 
            var order = new ExchangeOrder()
            {
                id = pReservedID.ToString(),
                updated = Cramos.Now(),
                account = cramos.getAccount(),
                asset = pAsset.id,             
                size = pOrder.Quantity,
                price = pOrder.OrderType == OrderType.Market ? null : pOrder.Price,
                direction = pOrder.Side == OrderSide.Buy ? ExchangeOrder.DIRECTION.OPEN : ExchangeOrder.DIRECTION.CLOSE,      
            };

            if (pOrder.ReduceOnly.Value)
                      order.flags = (order.getFlags() | ExchangeOrder.FLAGS.REDUCE_ONLY);
          
            /*  if (pOrder.i)
                  order.flags = (long) (order.getFlags() | ExchangeOrder.FLAGS.IOC);*/

            if (pOrder.OrderType == OrderType.Market)
                order.type = ExchangeOrder.TYPE.MARKET;

            if (pOrder.OrderType == OrderType.Limit)
                order.type = ExchangeOrder.TYPE.LIMIT;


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
        /*
        private bool handleOrderError(CryptoExchange.Net.Objects.WebCallResult<BybitOrder> pResult, Position pPosition)
        {
            Log.breach("Had order error (" + (pResult.Error?.Message ?? "empty") + ") with position (" + Utils.Unpack(pPosition.asset) + ")");

            return true;
        }
        */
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
                var callResult = await client().V5Api.Trading.CancelAllOrderAsync(CATEGORY, pSymbol);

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

      

        public BybitRestClient client()
        {
            if (this._client!=null)
                return this._client;

            var accInfo = this.cramos.config.getAccountKeys("BBF");

            Log.info("BBF", "Using Bybit account (" + accInfo.account + ") on restapi");

            if (accInfo.endpoint?.ToLower().Contains("test") == true)
                BybitApiAddresses.Default = BybitApiAddresses.TestNet;

            this._client = new BybitRestClient(x =>
            {
                x.ApiCredentials = new ApiCredentials(accInfo.key, accInfo.secret);
            }); 

            return _client;
        }

        private BybitSocketClient socket()
        {

            if (this._socket != null)
                return this._socket;

            var account = this.cramos.config.getAccountKeys("BBF");

            Log.info("FTX", "Using Bybit account (" + account.account + ") on websocket");

            if (account.endpoint?.ToLower().Contains("test") == true)
                BybitApiAddresses.Default = BybitApiAddresses.TestNet;

            this._socket = new BybitSocketClient(x =>
            {
                x.ApiCredentials = new ApiCredentials(account.key, account.secret);
            });
            
            /*
            //    SubaccountName = account.account,
                //rec = true,
                //ReconnectInterval = new TimeSpan(0, 0, 1),
                //MaxReconnectTries = 60,
                LogWriters = new List<Microsoft.Extensions.Logging.ILogger>() {
                    this.cramos.mod<Logger>(),
                    this
                }
            */

            return this._socket;
        }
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

      

        async public override Task<bool> setLeverage(double pLeverage)
        {
            var result = await this.client().V5Api.ExchangeData.GetLinearInverseSymbolsAsync(CATEGORY);

            if (result.Success == false)
            {
                Log.breach("Error settings leverage (" + pLeverage + ") on bybit client");
                return false;
            }

            foreach (var asset in result.Data.List)
                if (this.doesQualify(asset) && Cramos.get().getAssets().getSelected(Asset.FLAGS.WHITELISTED).Select(x => x.symbol).Contains(asset.Name))
                {
                    var res = await this.client().V5Api.Account.SetLeverageAsync(CATEGORY, asset.Name, (decimal)pLeverage, (decimal)pLeverage);
                    if (res.Success)
                        Log.debug("BYBIT", "Set leverage for ("+asset.Name+") to ("+pLeverage.R()+")");

                }

            return true;
        }

        async public override Task<DateTimeOffset?> getServerTime()
        {

            var result = await this.client().V5Api.ExchangeData.GetServerTimeAsync();

            if (result.Success == false)
            {
                Log.breach("Error getting server time on bybit");
                return null;
            }

            return new DateTimeOffset(result.Data.TimeSecond);
        }
         

        void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {

            if (exception != null)
            {
                Log.breach("BYBIT error have exception (" + (exception != null ? "Y" : "N") + "), with text: " + formatter(state, exception));
                Counters.get().ExchangeConnError++;
                this.cramos.mod<Cluster>().requestTradingSuspension(null, "Exchange connection reset", 10);
            }
            else
                Log.info("BYBIT", formatter(state, exception));
        }

        bool ILogger.IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        IDisposable ILogger.BeginScope<TState>(TState state)
        {
            return null;
        }
/*
        async public override Task<List<(string account, string symbol, Decimal size, Decimal cost)>> getOpenPositions()
        {
            var result = await this.client().UsdPerpetualApi.Account.GetPositionsAsync();

            if (result.Success == false)
            {
                Log.breach("Couldn't fetch positions on bybit");
                return null;
            }

            var m = new Matrix(20);

            var positions = result.Data.Where(x => x.Quantity > 0);      

            m.addFrom<BybitPositionUsd, string>(positions, x => x);
            m.addFrom<BybitPositionUsd, Decimal>(positions, x => ((double)x).R(4));

            //   m.printVertical(x => Log.debug("FTX-POS", x));

            return positions.Select(x => (cramos.getAccount(), x.Symbol, x.Quantity, x.EntryPrice)).ToList();
        }*/
        
        public override async Task<bool> cancelAllOrders()
        {
            foreach (var asset in this.cramos.getAssets().getSelected())
                if (asset.getExchangeClient()==this)
                    await this.cancelAllOrders(asset.symbol);

            return true;
        }
        public override string getName()
        {
            return "bybit";
        }
    }
}
