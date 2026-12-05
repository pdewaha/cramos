using Cramos.Framework;
using CryptoExchange.Net.Authentication;
using Microsoft.VisualBasic;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static Slapper.AutoMapper;

namespace Cramos
{
    public class SimExchangeClient : ExchangeClient
    {

        public override Asset.TYPE flags => Asset.TYPE.SPOT | Asset.TYPE.FUTURE;
        private new Account account;
        private double leverage;

        private SemaphoreSlim semaphore;
        private SimExchange exchange;
        //private Timeline timeline;
        private ExchangeQueue eq;
        public override EXU.TYPE feeds => EXU.TYPE.MBP1 | EXU.TYPE.STATISTICS | EXU.TYPE.MOB | EXU.TYPE.TRADE;
        protected ExchangeClient realExchange;
        private MultiFileWriter _writer;

        public SimExchangeClient(Cramos pCramos, ExchangeClient pReplacementExchange) : base(pCramos)
        {
            this.semaphore = new SemaphoreSlim(1);
            this.realExchange = pReplacementExchange;
          //  this.timeline = Cramos.get().getTimeline();
            this.exchange = Cramos.get().getSimExchange();

            this.account = new Account()
            {
                quote = "USDT",
                free = 50000,
                //makerfee = 0.001m,
                maxleverage = 3,
                //takerfee = 0.001m,
            };
        }
        /*
        async public override Task<ExchangeOrder> placeOrderFor2(Asset pAsset, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pOrderPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY)
        {

            this.timeline.enqueue(this.exchange.ping, Cramos.Now(), 0);


            return await this.exchange.server(Cramos.Now(), pAsset, pDirection, pType, pOrderPrice, pSize, pTrailingStop, pOptions);
            return 
        }

        */
        async public override Task<bool> placeOrderFor(Asset pAsset, ExchangeOrder.SIDE pSide, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pOrderPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null, string pReservedID = null)
        {
            return this.exchange.placeOrderFor(Cramos.Now(), pAsset, pSide, pDirection, pType, pOrderPrice, pSize, pTrailingStop, pOptions, pImmediateTP, pImmediateSL, pReservedID);
        }

        /*
        async public override Task<List<(string account, string symbol, Decimal size, Decimal cost)>> getOpenPositions()
        {
            return null;
        }
        */

        public void receiveUpdate(iUpdate pUpdate)
        {
            if (this._writer != null)
            {
                if (pUpdate is OrderUpdate)
                    this._writer.ingest(pUpdate);
                
                if (pUpdate is PNLUpdate)
                    this._writer.ingest((pUpdate as PNLUpdate).pnl);
            }
        }

        async public override Task<bool> cancelOrder(string pSymbol, Guid pRID)
        {            
            return this.exchange.cancelOrder(Cramos.Now(), pSymbol, pRID);
        }


        async public override Task<ExchangeOrder> modifyOrder(ExchangeOrder pOrder, decimal? pPrice_OR_Trailing, decimal? pSize)
        {
            return this.exchange.modifyOrder(Cramos.Now(), pOrder, pPrice_OR_Trailing, pSize);
        }

        async public override Task<bool> sellAllPositions(string pAsset = null)
        {

            return this.exchange.ping();
        }
         
    
        
        async public override Task<bool> cancelAllOrders()
        {
            return this.exchange.cancelAllOrders(Cramos.Now());
        }

        async public override Task<bool> close()
        {

            return true;
        }

        async public override Task<List<Account>> getAccountInformation()
        {
            return new List<Account>() { this.account };
        }
        /*
        async public override Task<decimal> getAvailableBalance()
        {
            return this.account.free;
        }
        /*
        async public override Task<bool> spool(DateTimeOffset pStart, DateTimeOffset pStop)
        {
            this.cramos.mod<Tardis>().replay(this.eq.ingest, pStart, pStop);

            return true;
        }*/

        /*public override Task<bool> subscribe(/*Asset pAsset/*, Action<OBTracker> pOBCB*//*)
        {
            throw new NotImplementedException();
        }

        public override Task<bool> unsubscribe()
        {
            throw new NotImplementedException();
        }*/

        public override Task<int?> subscribeToUpdates()
        {
            throw new NotImplementedException();
        }
        async public override Task<List<Asset>> fetchAssets(Assets pAssets)
        {
            return this.cramos.db.loadAssets();
        }

         
        async public override Task ping()
        {

        }

        async public override Task<bool> cancelAllOrders(string pSymbol)
        {
            return this.exchange.cancelAllOrders(Cramos.Now(), pSymbol);
        }

        async public override Task<bool> setLeverage(double pLeverage)
        {
            this.leverage = pLeverage;
            this.exchange.setLeverage(this.leverage);

            return true;
        }

        async public override Task<DateTimeOffset?> getServerTime()
        {
            return (DateTimeOffset?)Cramos.Now();
        }

        public override Task speedTest()
        {
            throw new NotImplementedException();
        }

        async public override Task<bool> unsubscribeUpdates(int pSubscriptionId)
        {
            return true;
        }


        public static Dictionary<ExchangeClient.EXCHANGE, ExchangeClient> spawnExchanges()
        {

            var result = new Dictionary<ExchangeClient.EXCHANGE, ExchangeClient>();
            foreach (var item in Cramos.get().mod<Exchanges>().getExchanges())            
                result.Add(item.Key, new SimExchangeClient(Cramos.get(), item.Value));

            return result;
            /*
            return new Dictionary<ExchangeClient.EXCHANGE, ExchangeClient>() { { EXCHANGE.FTX; new SimExchange(Cramos.get()) } };

            var result = new Dictionary<ExchangeClient.EXCHANGE, ExchangeClient>();

            foreach (var value in Enum.GetValues(typeof(ExchangeClient.EXCHANGE)))
            {
                var exchange = new SimExchangeClient(Cramos.get());
                // exchange.init().GetAwaiter().GetResult();
                result.Add((ExchangeClient.EXCHANGE)value, exchange);
            }

            return result;*/
        }
         
        async public override Task<List<ExchangeOrder>> getOpenOrders(string pSymbol = null)
        {
            return this.exchange.getOpenOrders(Cramos.Now(), pSymbol);
        }

        public override string getName() => this.realExchange?.getName();

        public override void setDetailedLogging(string pCategory)
        {
            this._writer = new MultiFileWriter(this.cramos, "notebooks", "files", "Strategies",  pCategory);
            this._writer.allocate(typeof(PNL), "pnl");
            this._writer.allocate(typeof(OrderUpdate), "orders");
        }
    }
}
