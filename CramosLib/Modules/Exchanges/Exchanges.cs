using Dapper;
using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Cramos
{

    public class Exchanges : Module
    {
        protected Dictionary<ExchangeClient.EXCHANGE, ExchangeClient> exchanges;


        public Exchanges(Cramos pCramos) : base(pCramos)
        {
            this.exchanges = new Dictionary<ExchangeClient.EXCHANGE, ExchangeClient>();
            this.exchanges[ExchangeClient.EXCHANGE.CME] = new CMEExchangeClient(this.cramos);
            //this.exchanges[ExchangeClient.EXCHANGE.BBF] = new ByBitFuturesClient(this.cramos);
            //     this.exchanges[ExchangeClient.EXCHANGE.BBS] = new ByBitSpotClient(this.cramos);
            //     this.exchanges[ExchangeClient.EXCHANGE.BIF] = new BinanceFuturesClient(this.cramos);
            //this.exchanges[ExchangeClient.EXCHANGE.BIS] = new BinanceSpotClient(this.cramos);
            //      this.exchanges[ExchangeClient.EXCHANGE.FTX] = new FTXExchangeClient(this.cramos);
        }
        /*
        async public Task resetExchangeAccount(Assets pAssets)
        {
            var ftx = this.getExchangeFor(ExchangeClient.EXCHANGE.FTX);

            //await ftx.cancelAllOrders();
            //await ftx.sellAllPositions();

            foreach (var asset in pAssets.getSelected(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED))
                await this.mod<Broker>().resetAsset(asset);

            if (await this.mod<Accounting>().Synchronize() == false)
                throw new Fail("Accounting sync fail");
        }


        */
        async public override Task<bool> init()
        {
            return true;
        }

        async public override Task<bool> start()
        {
            if (await base.start() == false)
                return false;

            Log.info("EXCHANGES", "Exchanges initialised (" + this.exchanges.Count() + ")");

            Counters.get().Exchanges = this.exchanges.Count();

            return true;
        }

        async public override Task close()
        {
            base.close();

            foreach (var exchg in this.exchanges)
                exchg.Value.close();

            this.exchanges.Clear();
        }

        public string[] getExchangeIdentifiers()
        {
            return this.getExchanges().Select(x => x.Value.GetType().Name).ToArray();
        }

        async public Task prepareForStrategy(UniqueAssetStrategy pStrategy)
        {
          //  this.exchanges[ExchangeClient.EXCHANGE.BBS] = new ByBitSpotClient(this.cramos);
            this.exchanges[ExchangeClient.EXCHANGE.BBF] = new ByBitFuturesClient(this.cramos);            
            //this.exchanges[ExchangeClient.EXCHANGE.BIS] = new BinanceSpotClient(this.cramos);            

            await this.mod<Broker>().setLeverage((Decimal)pStrategy.parms.leverage);

            /*            foreach (var account in this.mod<Accounting>().getAccounts().Values)
                        {
                            if (account
                        }*/

            foreach (var xchg in this.exchanges.Values)
            {
                xchg.cancelAllOrders();

                if (pStrategy.flags.HasFlag(IStrategy.FLAGS.WIPEPOSITIONS))
                {
                    xchg.sellAllPositions();
                }
            }

            Log.info("EXCHANGES", "Possibly changed accounts du to strategy adaptation, synchronizing accounting");
            this.mod<Accounting>().Synchronize();
        }

        public virtual void setExchanges(Dictionary<ExchangeClient.EXCHANGE, ExchangeClient> pExchanges)
        {
            this.exchanges = pExchanges;

            Counters.get().Exchanges = this.exchanges.Count();

        }

        public virtual ExchangeClient getExchangeFor(ExchangeClient.EXCHANGE pName)
        {
            return this.exchanges.ContainsKey(pName) ? this.exchanges[pName] : null;
        }

        public virtual Dictionary<ExchangeClient.EXCHANGE, ExchangeClient> getExchanges()
        {
            return this.exchanges;
        }
        async public Task<bool> measureLatencies(int pSamples = Settings.LATENCY_SAMPLES)
        {

            Log.info("CRAMOS", "Starting latency measure routine..");

            foreach (var xchg in this.getExchanges())
                await xchg.Value.measureLatency(pSamples);

            return true;
        }

        public ExchangeClient.EXCHANGE? getExchangeKeyForTardis(string pExchangeName)
        {
            foreach (var exchg in this.exchanges)
                if (exchg.Value.getName().ToLower() == pExchangeName.ToLower())
                    return exchg.Key;

            return null;
        }
    }
}
