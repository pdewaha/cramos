using MathNet.Numerics.Financial;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Keras;
using Terminal.Gui;

namespace Cramos
{
    public class ExchangeQueue : ConcurrentWorker<EXU>
    {

        private Action<EXU> customCallback;

        public ExchangeQueue(Cramos pCramos, Action<EXU> pCustomCallback) : base(pCramos)
        {
            //    this.obs = new Dictionary<long, OBTracker>();
            this.customCallback = pCustomCallback;
        }

        public void setCustomCallback(Action<EXU> pC)
        {
            this.customCallback = pC;
        }


        protected override bool callback(EXU pExu)
        {
            if (this.customCallback != null)
               this.customCallback(pExu);
            else
            {
                Bus.publishData(Cramos.get().getAsset(pExu.asset), pExu);
            }
            /*
            if (pPayload != null && pPayload.ob != null)
                return analyzeOrderBookUpdate(pPayload);

            if (pPayload != null && pPayload.order != null)
                return analyzeOrder(pPayload);

            if (pPayload != null && pPayload.exu != null && this.obs.ContainsKey(pPayload.asset.id))
                return analyzeTrade(pPayload);
            */
            return true;
        }

        /*
        public bool precookOrderbook(EQItem pPayload)
        {
            var obu = pPayload.ob;
            var asset = pPayload.asset;

            var payloadAsks = obu.asks.Select(x => (x.price, x.size)).ToArray();
            var payloadBids = obu.bids.Select(x => (x.price, x.size)).ToArray();

            if (obu.full)
            {
                if (this.cramos.isMute() == false)
                    Log.debug("EQ", "Full orderbook sync");

                Counters.get().OrderBookFullsets++;

                this.obs[asset.id] = new OBTracker(asset);
                this.obs[asset.id].init(payloadAsks, payloadBids);
            }
            else
            {

                if (this.obs.ContainsKey(asset.id) && this.obs[asset.id] != null)
                {

                    Counters.get().OrderBookChanges++;
                    var ob = this.obs[asset.id];

                    ob.absorb(payloadAsks, payloadBids);

                    /*
                    if (Counters.get().OrderBookChanges % 200 == 199)
                    {
                        Log.info("EQ", "Faking error");
                        ob.asks[ob.asks.Keys.First()] = 1;
                    }
                    

                    return true;
        */
        /*
        if (ob.isCheckDue()==false)
            return true;

        if (this.exchange.isOBValid(ob, obu.checksum))
        {
            /*if (this.cramos.isMute() == false)
                Log.debug("EQ", "Orderbook change update");*/
        /*
        }
        else
        {
            Counters.get().OrderBookCRCError++;

            if (this.cramos.isMute() == false)
                Konsole.debug("Error on (" + asset.fqsymbol + ") orderbook crc, reconnecting");
            /*
            if (this.exchange.unsubscribe(asset).GetAwaiter().GetResult())
                this.exchange.subscribe(asset).GetAwaiter().GetResult();
            *//*
            this.obs.Remove(asset.id);
            return false;
        }*//*
    }
    else
        Log.info("FTX", "Asset ("+asset.symbol+") has no orderbook, waiting for full sync");
}

return true;
}
*//*
        public bool analyzeOrderBookUpdate(EQItem pPayload)
        {

            var result = new List<EXU>();
            var ob = pPayload.ob;

            foreach (var item in ob.bids)
            {

                var e = new EXU()
                {
                    //id = pTrade.getID(),
                    type = (short)(ob.full ? EXU.TYPE.OB_SNAPSHOT : EXU.TYPE.OBCHANGE),
                    asset = pPayload.asset.id,
                    datetime = pOBT.getTimestamp(),
                    delay = pPayload.delay,
                    price = item.price,
                    sequence = pSequence,
                    //   change = pOB,
                    size = item.size,
                    side = (short)EXU.SIDE.BUY
                };

                result.Add(e);
            }

            foreach (var item in ob.asks)
            {

                var e = new EXU()
                {
                    //id = pTrade.getID(),
                    type = (short)(ob.full ? EXU.TYPE.OB_SNAPSHOT : EXU.TYPE.OBCHANGE),
                    asset = pPayload.asset.id,
                    datetime = pOBT.getTimestamp(),
                    delay = (pOBT.getLocalTimestamp() - pOBT.getTimestamp()).Ticks,
                    price = item.price,
                    sequence = pSequence,
                    //   change = pOB,
                    size = item.size,
                    side = (short)EXU.SIDE.SELL
                };

                result.Add(e);
            }

            return true;
        }

        public bool analyzeOrder(EQItem pPayload)
        {
            var orderUpdate =pPayload.order;

            Counters.get().OrderUpdates++;

            Bus.notifyLocal(orderUpdate);

            return true;
        }

        public bool analyzeTrade(EQItem pPayload)
        {
            Bus.notifyLocal(new EXUUpdate(pPayload.exu));
            /*
            var tradeUpdate = new TradeUpdate(pPayload.trade.ToNew(this.obs[pPayload.asset.id].ToRawOB(25)), cramos.getAccount()) { isRealtime = true };            
                       
            Counters.get().Trades++;

            Bus.notifyLocal(tradeUpdate);
            */
            /*
            return true;
        }
*/
        public void ingest(EXU pP)
        {
            this.enqueue(pP);
        }

    }
}
