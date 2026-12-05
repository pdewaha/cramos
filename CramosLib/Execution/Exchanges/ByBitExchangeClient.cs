using Bybit.Net.Clients;
using Bybit.Net.Enums;
using Bybit.Net.Objects;
using Bybit.Net.Objects.Models;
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

namespace Cramos
{ 
    /***
     * 
     * Particularity, TakeProft & StopLoss etc, need signed size (-1, 1)
     * Bybit linear => USD Perpertuals on bybit
     */

    abstract public class ByBitExchangeClient : ExchangeClient, ILogger
    {
        protected const string IGNORE_COOKIE = "IGNORE";

        protected BybitRestClient _client;
        protected BybitSocketClient _socket;

        public ByBitExchangeClient(Cramos pCramos) : base(pCramos)
        {

        }


        async public override Task<bool> close()
        {
            if (this._socket != null)
                this._socket.UnsubscribeAllAsync();

            //this.cramos.mod<Tardis>().stopStream(this);

            return true;
        }

         
        async public override Task<bool> unsubscribeUpdates(int pSubscriptionId)
        {

            await this.socket().UnsubscribeAsync(pSubscriptionId);

            return true;
        } 
         

         /*
        protected bool handleOrderError(CryptoExchange.Net.Objects.WebCallResult<BybitOrder> pResult, Position pPosition)
        {
            Log.breach("Had order error (" + (pResult.Error?.Message ?? "empty") + ") with position (" + Utils.Unpack(pPosition.asset) + ")");

            return true;
        }
          /*
      

        public BybitRestClient client()
        {
            if (this._client!=null)
                return this._client;

            var accInfo = this.cramos.config.getAccountKeys("BBS");

            Log.info("FTX", "Using Bybit account (" + accInfo.account + ") on restapi");

            if (accInfo.endpoint.ToLower().Contains("test"))
                BybitApiAddresses.Default = BybitApiAddresses.TestNet;

            this._client = new BybitRestClient(x =>
            {
                x.ApiCredentials = new ApiCredentials(accInfo.key, accInfo.secret);
            });

            return _client;
        }
          */

        protected BybitSocketClient socket()
        {

            if (this._socket != null)
                return this._socket;

            var account = this.cramos.config.getAccountKeys("BBS");

            Log.info("FTX", "Using Bybit account (" + account.account + ") on websocket");

            if (account.endpoint.ToLower().Contains("test"))
                BybitApiAddresses.Default = BybitApiAddresses.TestNet;

            this._socket = new BybitSocketClient(x =>
            {
                x.ApiCredentials = new ApiCredentials(account.key, account.secret);
            }
                
            //    SubaccountName = account.account,
                /*rec = true,
                ReconnectInterval = new TimeSpan(0, 0, 1),*/
                //MaxReconnectTries = 60,
                /*LogWriters = new List<Microsoft.Extensions.Logging.ILogger>() {
                    this.cramos.mod<Logger>(),
                    this
                }*/
            );
            return this._socket;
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
         
        public override async Task<bool> cancelAllOrders()
        {
            foreach (var asset in this.cramos.getAssets().getSelected())
                if (asset.getExchangeClient()==this)
                    await this.cancelAllOrders(asset.symbol);

            return true;
        }
        
   
    }
}
