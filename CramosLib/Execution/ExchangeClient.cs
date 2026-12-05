using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    abstract public class ExchangeClient
    {


        abstract public Asset.TYPE flags { get; }
        abstract public EXU.TYPE feeds { get; }

        public enum EXCHANGE
        {
            CME, // CME GLOBEX
            BIS, // Binance Spot
            BIF, // Binance Futures
            BBS, // Bybit Spot
            BBF  // Bybit Futures
        };

        private readonly SemaphoreSlim semaphore;
        protected Cramos cramos;
        protected double latency;

        protected RingBuffer<Sample<double>> timings;

        public ExchangeClient(Cramos pCramos)
        {
            this.cramos = pCramos;
            this.timings = new RingBuffer<Sample<double>>(99999);
            this.semaphore = new SemaphoreSlim(1);
        }

        //abstract public Task<bool> init();

        abstract public void setDetailedLogging(string pCategory);
        abstract public string getName();

        //abstract public Task<bool> subscribe();
        //abstract public Task<bool> unsubscribe();

        // We won't get trigger updates throught this channel, btw
        abstract public Task<List<ExchangeOrder>> getOpenOrders(string pSymbol=null);
        abstract public Task<int?> subscribeToUpdates();
        abstract public Task<bool> unsubscribeUpdates(int pSubscriptionId);
        abstract public Task<List<Asset>> fetchAssets(Assets pAssets);
        //abstract public Task<bool> getOpenOrders();            
        //abstract public Task<History> getMarketData(Asset pSymbol);

        //abstract public Task<bool> spool(DateTimeOffset pStart, DateTimeOffset pStop);
 
  //      abstract public Task<List<(string account, string symbol, Decimal size, Decimal cost)>> getOpenPositions();

        abstract public Task<bool> cancelAllOrders();
        abstract public Task<bool> sellAllPositions(string pSymbol=null);
        abstract public Task<ExchangeOrder> modifyOrder(ExchangeOrder pOrder, decimal? pPrice_OR_Trailing, decimal? pSize);
        abstract public Task<bool> cancelOrder(string pSymbol, Guid pRID);
        abstract public Task<bool> cancelAllOrders(string pSymbol);
        abstract public Task<bool> placeOrderFor(Asset pAsset, ExchangeOrder.SIDE pSide, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null, string pReservedID=null);
        abstract public Task<bool> setLeverage(double pLeverage);
        abstract public Task<DateTimeOffset?> getServerTime();
        abstract public Task<bool> close();
        //abstract public Task<decimal> getAvailableBalance();
        //abstract public Task<List<RawTrade>> fetchTrades(Asset pAsset, DateTimeOffset pStart, DateTimeOffset pFinish);
        //abstract public Task<bool> getTradeHistory(long pAssetID, string pSymbol, DateTimeOffset pStartPoint, Func<Update, Task> pFillCallback);
        abstract public Task<List<Account>> getAccountInformation();
        abstract public Task ping();
        abstract public Task speedTest();
         

        public double getEstimatedLatency()
        {
            return this.timings.Count() == 0 ? Settings.HARD_LATENCY : (timings.Average(x => x.sample)) - 10d;
        }

        async public Task<(double max, double min, double mean, int samples)?> getLatencies()
        {
            
            await this.semaphore.WaitAsync();
            try
            {
                if (this.timings.Count() == 0)
                    return null;

                var result = (this.timings.Max(x => x.sample), this.timings.Min(x => x.sample), this.timings.Average(x => x.sample), this.timings.Count());

                this.timings.Clear();

                return result;
            }
            finally
            {
                this.semaphore.Release();
            }
        }

        async public Task registerLatency(long pTS, double pMilliSeconds)
        {
            await this.semaphore.WaitAsync();
            try { 
                this.timings.Add(new Sample<double>(pTS, pMilliSeconds));
            }
            finally
            {
                this.semaphore.Release();
            }
        }

        async public Task<bool> measureLatency(int pSamples)
        {
            var name = this.GetType().Name;
            var samples = Math.Min(Math.Max(0, pSamples), 50);
            this.timings.Clear();

            Log.info("SPEED", "Measuring (" + name + "), please stand by...");

            for (var i = 0; i < samples; i++)
            {

                double latency = 0d;
                using (var c = crono.start("MeasureLatency"))
                {
                    await this.speedTest();
                    latency = c.getRuntime().TotalMilliseconds / 2d;
                }

                var now = DateTimeOffset.UtcNow.ToNanos();

                this.timings.Add(new Sample<double>(now, latency));

                await Task.Delay(500);
                //this.cramos.progressTick("#");
                
            }


            Log.info("SPEED", "For exchange (" + name + ") have (" + timings.Count() + ") samples with times (tohop) average (" + timings.Average(x=>x.sample).R(2) + "ms) and min (" + timings.Min(x=>x.sample).R(2) + "ms) and max (" + timings.Max(x=>x.sample).R(2) + "ms), estimated latency (" + getEstimatedLatency().R(2) + "ms)");

            return true;
        }
    }
}

