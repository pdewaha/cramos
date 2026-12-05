using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class HeartbeatMonitor
    {
        public enum STATE
        {
            NULL, CONNECTED
        }

        public class tradePad
        {
            public DateTimeOffset lastRequest;
            public Asset asset;
            public STATE state;
            public long tradeCounter;
            public long orderCounter;
        }

        private class orderPad
        {
            public DateTimeOffset lastRequest;
            public ExchangeClient exchange;
            public string account;
            public STATE state;
            public int subscriptionID;
            public long counter;
        }

        public Cramos cramos;
        private SemaphoreSlim semaphore;
        private ConcurrentDictionary<long, tradePad> tradeLookup;
        private List<orderPad> orderLookup;
        //private Action<OrderUpdate> orderUpdateCallback;
        private DateTimeOffset? lastCheck;

        public HeartbeatMonitor(Cramos pCramos)
        {
            this.cramos = pCramos;
            this.tradeLookup = new ConcurrentDictionary<long, tradePad>();
            this.orderLookup = new List<orderPad>();
            this.semaphore = new SemaphoreSlim(1);
          //  this.orderUpdateCallback = pOrderUpdateCallback;
        }

        private tradePad getTradePad(long pAssetID)
        {
            return this.tradeLookup.ContainsKey(pAssetID) ? this.tradeLookup[pAssetID] : null;
        }

        private orderPad getOrderPad(long pAssetID, string pAccount)
        {
            var asset = this.cramos.getAssets().get(pAssetID);

            if (asset == null)
                throw new Exception("Couldn't find asset in orderPad allocation (" + pAssetID + ")");

            var exch = this.cramos.mod<Exchanges>().getExchangeFor(asset.getExchange());

            return this.orderLookup.Where(x => x.exchange == exch && x.account == pAccount).FirstOrDefault();
        }


        public tradePad[] getConnections() {

            var actives = this.tradeLookup.Values.Where(x => x.state == STATE.CONNECTED).ToList();

            return actives.ToArray();
        }

        public bool preHeatAssets(List<Asset> pFundamentals)
        {
            /*
            var candidates = this.cramos.getAssets().getSelected();

            if (pFundamentals != null)
                candidates.AddRange(pFundamentals);
            */

            if (pFundamentals == null)
                return true;

            var candidates = pFundamentals;

            Log.info("HBMONITOR", "Relaying ("+ candidates.Select(x=>x.symbol).ToArray().limit(999)+")");

            foreach (var asset in candidates)
                if (this.getTradePad(asset.id) == null)
                {
                    this.allocateTrade(asset.id);

                    if (this.cramos.isTest())
                        this.allocateOrder(asset.id, "TestStrategy");
                }

            return true;
        }


        async public Task check(bool pReport=false)
        {
            try
            {
              /*  if (pFilterIfOverrun && (lastCheck.HasValue == false || (Cramos.RealNow() - lastCheck.Value).TotalSeconds < 2))
                    return;*/

                this.lastCheck = Cramos.RealNow();

                await this.semaphore.WaitAsync();

                Log.debug("HBMONITOR", "Checking heartbeat");

                foreach (var pad in this.tradeLookup.Values.ToArray())
                    await this.analyze(pad);

                foreach (var pad in this.orderLookup.ToArray())
                    await this.analyze(pad);


                var trades = this.getAssetStreams();
                var orders = this.getOrderStreams();

                var orphans = (this.tradeLookup.Count() + this.orderLookup.Count()) - orders.Count() - trades.Count();


                Counters.get().OrderBookConns = trades.Count();
                Counters.get().TradeConns = trades.Count();
                Counters.get().OrderConns = orders.Count();
                Counters.get().OrphanConns = orphans;

                /*   if (pReport)
                       Log.info("HBMONITOR", "#(" + trades.Count() + ") trades connections active, #(" + (orders.Count())+ "), with (" + String.Join(",", orders) + ") order streams open, with (" + orphans + ") orphans");*/
            }
            finally
            {
                this.semaphore.Release();
            }
        }

        public List<string> getAssetStreams()
        {
            return this.tradeLookup.Values.Where(x => x.state == STATE.CONNECTED).Select(x => x.asset.symbol).ToList();
        }

        public List<string> getOrderStreams()
        {
            return this.orderLookup.Where(x => x.state == STATE.CONNECTED).Select(x => x.exchange + ":" + x.account).ToList();
        }


        async public Task absorb(HeartbeatUpdate pUpdate)
        {
            try
            {
                await this.semaphore.WaitAsync();

                foreach (var item in pUpdate.workitems)
                {
                    var hit = this.getTradePad(item);

                    if (hit == null)
                        this.allocateTrade(item);
                    else
                        hit.lastRequest = Cramos.RealNow();

                    var orderLink = this.getOrderPad(item, pUpdate.account);

                    if (orderLink == null)
                        this.allocateOrder(item, pUpdate.account);
                    else
                        orderLink.lastRequest = Cramos.RealNow();
                }


            }
            finally
            {
                this.semaphore.Release();
            }

            await this.check(false);            

        }

        async private Task analyze(tradePad pPad)
        {

            var age = (Cramos.RealNow() - pPad.lastRequest).TotalSeconds;

            if (age > Settings.SUBSCRIPTION_TTL && pPad.asset.isFundamental==false && pPad.state == STATE.CONNECTED)
                await this.disconnectTrades(pPad);

            if ((age < Settings.SUBSCRIPTION_TTL || pPad.asset.isFundamental) && pPad.state == STATE.NULL)
                await this.connectTrades(pPad);

        }

        async private Task analyze(orderPad pPad)
        {

            var age = (Cramos.RealNow() - pPad.lastRequest).TotalSeconds;

            if (age > Settings.SUBSCRIPTION_TTL && pPad.state == STATE.CONNECTED)
                await this.disconnectOrders(pPad);

            if (age < Settings.SUBSCRIPTION_TTL && pPad.state == STATE.NULL)
                await this.connectOrders(pPad);

        }

        async private Task disconnectTrades(tradePad pPad)
        {
            try
            {
                Log.debug("HBMONITOR", "Disconnecting asset trade subscription (" + pPad.asset.symbol + ")");

                var result = (await this.cramos.mod<Exchanges>().getExchangeFor(pPad.asset.getExchange()).unsubscribe(pPad.asset));
                if (result == false)
                    throw new Exception();


            }
            catch (Exception e)
            {
                Log.error("HBMONITOR", "Couldn't disconnect TradeUpdates");
            }
            finally
            {
                pPad.state = STATE.NULL;
                tradePad tmp = null;
                this.tradeLookup.Remove(pPad.asset.id, out tmp);
            }
        }

        async private Task connectTrades(tradePad pPad)
        {/**
            try
            {
                Log.debug("HBMONITOR", "Connecting trade subscription (" + pPad.asset.symbol + ")");

                var result = (await this.cramos.mod<Exchanges>().getExchangeFor(pPad.asset.getExchange()).subscribe(pPad.asset/*, this.tradeUpdateCallback, receiveOBCallback*//*));*/
            /*
                if (result == false)
                    throw new Exception();
                */
//                var success = (await this.cramos.mod<Exchanges>().getExchangeFor(pPad.asset.getExchange()).subscribeOrderBooks(pPad.asset, receiveOBCallback));
/*
                pPad.state = STATE.CONNECTED;
            }
            catch (Exception e)
            {
                Log.error("HBMONITOR", "Couldn't connect TradeUpdates ("+e.Message+")", e);
                tradePad tmp = null;
                this.tradeLookup.Remove(pPad.asset.id, out tmp);
            }
    **/
        }

        private void receiveOBCallback(OBTracker pInput)
        {
        }

        async private Task connectOrders(orderPad pPad)
        {

            try
            {
                Log.debug("HBMONITOR", "Connecting order updates for account (" + pPad.account + ") on exchange (" + pPad.exchange + ")");

                var result = await pPad.exchange.subscribeToOrderUpdates(pPad.account);

                if (result.HasValue == false)
                    throw new Exception();

                pPad.subscriptionID = result.Value;
                pPad.state = STATE.CONNECTED;
            }
            catch (Exception e)
            {
                Log.warning("HBMONITOR", "Couldn't subscribe orders (" + pPad.exchange + ") for account (" + pPad.account + ")");
                this.orderLookup.Remove(pPad);
            }
        }

        async private Task disconnectOrders(orderPad pPad)
        {
            try
            {
                Log.debug("HBMONITOR", "Disconnecting order updates for account (" + pPad.account + ") on exchange (" + pPad.exchange + ")");

                var result = await pPad.exchange.unsubscribeOrderUpdates(pPad.account, pPad.subscriptionID);
                if (result == false)
                    throw new Exception();

            }
            catch (Exception e)
            {
                Log.error("HBMONITOR", "Couldn't disconnect order updates for (" + pPad.exchange + ") on account (" + pPad.account + ")");
            }
            finally
            {
                pPad.state = STATE.NULL;
                this.orderLookup.Remove(pPad);
            }
        }


        private void allocateTrade(long pAssetID)
        {

            var asset = this.cramos.getAssets().get(pAssetID);
            if (asset == null)
            {
                Log.warning("HBMONITOR", "Couldn't find asset with id (" + pAssetID + ")");
            }

            this.tradeLookup.TryAdd(asset.id, new tradePad() { asset = asset, lastRequest = Cramos.RealNow(), state = STATE.NULL, /*ob = new OBTracker(asset) */});
        }

        private void allocateOrder(long pAssetID, string pAccount)
        {
            var asset = this.cramos.getAssets().get(pAssetID);
            var exchange = this.cramos.mod<Exchanges>().getExchangeFor(asset.getExchange());

            this.orderLookup.Add(new orderPad() { account = pAccount, exchange = exchange, lastRequest = Cramos.RealNow(), state = STATE.NULL });
        }


        public bool receiveUpdate(Update pUpdate)
        {
            if (pUpdate is HeartbeatUpdate)
                this.absorb(pUpdate as HeartbeatUpdate).GetAwaiter().GetResult();


            if (pUpdate is TradeUpdate)
            {
                var update = pUpdate as TradeUpdate;
                var pad = this.getTradePad(update.asset);
                if (pad != null)
                    pad.tradeCounter++;
            }

            if (pUpdate is OrderUpdate)
            {
                var update = pUpdate as OrderUpdate;
                var pad = this.getTradePad(update.asset);
                if (pad != null)
                    pad.orderCounter++;
            }

            return true;
        }
    }
}
