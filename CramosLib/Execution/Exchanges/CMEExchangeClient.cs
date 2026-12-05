using Bybit.Net.Clients;
using Bybit.Net.Enums;
using Bybit.Net.Enums.V5;
using Bybit.Net.Interfaces.Clients.V5;
using Bybit.Net.Objects;
using Bybit.Net.Objects.Models;
using Bybit.Net.Objects.Models.Derivatives;
using Bybit.Net.Objects.Models.V5;
using Cramos.Commands;
using Cramos.Framework;
using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.CommonObjects;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.Sockets;
using DapperExtensions.Predicate;
using ICSharpCode.SharpZipLib.Checksum;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Security.AccessControl;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Terminal.Gui;
using static Bybit.Net.Enums.V5.OrderStatus;
using static Plotly.NET.StyleParam.DrawingStyle;
using static Slapper.AutoMapper;

namespace Cramos
{
    /***
     * 
     * Particularity, TakeProft & StopLoss etc, need signed size (-1, 1)
     * Bybit linear => USD Perpertuals on bybit
     */

    public class CMEExchangeClient : ByBitExchangeClient, ILogger
    {

        private const Category CATEGORY = Category.Linear;

        public override EXU.TYPE feeds => EXU.TYPE.MBP1 | EXU.TYPE.MOB | EXU.TYPE.TRADE | EXU.TYPE.STATISTICS | EXU.TYPE.STATUS;
        public override Asset.TYPE flags => Asset.TYPE.FUTURE;


        private MultiFileWriter _writer;

        public CMEExchangeClient(Cramos pCramos) : base(pCramos)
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


            return true;
        }
        async public override Task<ExchangeOrder> modifyOrder(ExchangeOrder pOrder, decimal? pPrice_OR_Trailing, decimal? pSize)
        {

            return null;
        }

        async public override Task<bool> cancelOrder(string pSymbol, Guid pRID)
        {

            return true;
        }


        async override public Task<List<Asset>> fetchAssets(Assets pAssets)
        {
          
            var assets = new List<Asset>();             
         
            assets.Add(new Asset("M6E.FUT") // Using the Parent Root
            {
                // Identifiers
                name = "M6E",
                symbol = "M6E.FUT",
                coin = "EUR",      // Base currency of the pair
                quote = "USD",     // Quote currency (Micro Euro trades in USD)
                exchange = EXCHANGE.CME.ToString(),  // Databento dataset: GLBX.MDP3

                // Precision & Tick Data
                // CME M6E Tick Size is 0.0001 (1 tick = $1.25)
                quoteprecision = 0.0001m,
                priceprecision = 0.0001m,

                // Quantity increment is 1 contract (12,500 EUR notional)
                baseprecision = 1.0m,

                // Fees (CME Globex Typical - adjust based on your clearing firm/FCM)
                // Note: Futures fees are usually fixed per-side, not percentages like Crypto.
                // These estimates represent a typical 'All-in' cost for Micros.
                makerfee = 0.25m, // Usually ~$0.20 - $0.40 per contract per side
                takerfee = 0.25m,

                // Metadata
                type = (int)Asset.TYPE.FUTURE,
                flags = 0,
                position = null
            });

            return assets;
        }

        async override public Task<List<Account>> getAccountInformation()
        {
            // todo
            /* var result = await this.client().V5Api.Account.GetBalancesAsync(AccountType.Unified);

             if (result.Success == false)
                 return null;
            */
            var output = new List<Account>();
            /*
            //todo
            foreach (var account in result.Data.List)
            {
                output.Add(new Account(ExchangeClient.EXCHANGE.BBF, Settings.STABLE_COIN, this.cramos.getAccount())
                {
                    budget = account.TotalWalletBalance ?? 0,
                    free = account.TotalAvailableBalance ?? 0,
                    updated = Cramos.Now(),
                    maxleverage = (decimal)this.cramos.mod<Config>().maxLeverage, //result.Data.Leverage
                    //makerfee = 0, //result.Data.MakerFee,
                    //takerfee = 0, //result.Data.TakerFee,
                });
            }
            */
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
            return null;
        }

        async public override Task<bool> unsubscribeUpdates(int pSubscriptionId)
        {

            await this.socket().UnsubscribeAsync(pSubscriptionId);

            return true;
        }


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
            return null;
        }

        async public override Task<bool> placeOrderFor(Asset pAsset, ExchangeOrder.SIDE pSide, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null, string pReservedID = null)
        {

            return false;

        }


        async public Task<bool> placeOrder(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null, string pRerservedID = null)
        {
            return false;
        }

        async public Task<ExchangeOrder> placeTriggerOrder(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pLimitPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY)
        {

            return null;
        }

        private ExchangeOrder fromBybitOrder(Asset pAsset, long pReservedID, BybitOrder pOrder)
        {

            return null;
        }

        async override public Task<bool> cancelAllOrders(string pSymbol = null)
        {

            return true;
        }


        public BybitRestClient client()
        {
            if (this._client != null)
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


            return this._socket;
        }


        async public override Task<bool> setLeverage(double pLeverage)
        {


            return true;
        }

        async public override Task<DateTimeOffset?> getServerTime()
        {
            return null;
        }


        void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {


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

            return true;
        }
        public override string getName()
        {
            return "CME";
        }
    }
}
