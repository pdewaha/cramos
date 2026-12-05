using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public class ExchangeObserver : co
    {

        private Dictionary<EXU.TYPE, SimpleMovingAverage> sma;

        public ExchangeObserver() {
            this.sma = new Dictionary<EXU.TYPE, SimpleMovingAverage>();
        }

        public bool register(Asset pAsset, EXU pX)
        {
            if (this.sma.ContainsKey(pX.type) == false)
                this.sma.Add(pX.type, new SimpleMovingAverage(10));

            var latency = (double)this.sma[pX.type].Update(pX.delay) / 1000000d;
            /*
            if (pX.type == EXU.TYPE.MOB)
            {
                Counters.get().OrderBookChanges++;
                Counters.get().OrderBookLatency = latency;
            }
            else
            if (pX.type == EXU.TYPE.OB_SNAPSHOT)
            {
                Counters.get().OrderBookFullsets++;
            }
            else
            if (pX.type == EXU.TYPE.LIQUIDATION)
            {
                Counters.get().Liquidations++;
                Counters.get().LiquidationLatency = latency;
            }
            else
            if (pX.type == EXU.TYPE.DISCONNECT)
            {
                Counters.get().Disconnects++;
            }
            else
            if (pX.type == EXU.TYPE.FUNDINGFEE)
            {
                Counters.get().Fundings++;
                Counters.get().FundingFeeLatency = latency;
            }
            else
            if (pX.type == EXU.TYPE.TRADE)
            {
                Counters.get().Trades++;
                Counters.get().TradeLatency = latency;
            }
            */
            return true;
        }
    }
}
