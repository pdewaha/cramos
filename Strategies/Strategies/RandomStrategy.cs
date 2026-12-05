using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos.Strategies.Strategies
{
    public class RandomStrategy : RemotableStrategyLogic
    {

        [Var]
        public double filterRatio { get; set; } = 1000;

        public override EXU.TYPE feeds => EXU.TYPE.TRADE;
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS | IStrategy.FLAGS.VERBOSE;

        int counter;

        public RandomStrategy() : base()
        {

        }
        public RandomStrategy(Params pParameters) : base(pParameters, new AtomicTradingAgent())
        {

        }

        public override void init()
        {
            this.counter = 0;
        }

        public override void callback(Asset pAsset, Instrument i, EXU pUpdate)
        {
            if (this.counter++ % this.filterRatio != 0)
                return;

            var now = Cramos.Now();
         
            if (now.Month==8 && now.Day==15 && now.Hour==0 & now.Minute == 20)
            {
                var b = true;
            }

            if (this.isBusy || this.haveOpenMarketOrders)
            {
              //  Log.console("Throttled");
                return;
            }

            if (this.haveLongPosition == false)
            {
                //Log.console("Market BUY & SELL test at " + this.asset.price);
                this.agent.openNow(ExchangeOrder.SIDE.LONG, 1, "BUYNOW", ExchangeOrder.FLAGS.EMPTY, 2, -2);
                return;
            }
            /*
                        if (this.havePosition)
                        {
                            this.agent.sellNow(1, )
                        } */
        }
    }
}
