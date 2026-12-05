using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Cramos.Strategies.Strategies
{
    public class FoolyStrategy : RemotableStrategyLogic
    {

        [Var]
        public decimal ticks { get; set; } = 2;

        [Var]
        public decimal lookback { get; set; } = 60;

        public override EXU.TYPE feeds => EXU.TYPE.TRADE;
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS | IStrategy.FLAGS.VERBOSE;


        public FoolyStrategy() : base()
        {

        }
        public FoolyStrategy(Params pParameters) : base(pParameters, new AtomicTradingAgent())
        {

        }

        public override void init()
        {
        }

        public override void callback(Asset pAsset, Instrument i, EXU pUpdate)
        {

            if (this.isBusy || this.haveLongPosition)
                return;

            var p = pAsset.price;

            Log.console("Data " + string.Join(',', i.metricIt(MicroMetric.ID.TRADEPRICE, (int)this.lookback)));

            var tmp = i.metricIt(MicroMetric.ID.TRADEPRICE, (int)this.lookback);

            var len = tmp.Count();

            var s = this.indicators.SimpleMovingAverage((int)len, len, tmp);
             
            var r = this.indicators.bbands(pAsset, len, len, 2, i.metricIt(MicroMetric.ID.TRADEPRICE, (int)this.lookback));

            var u = r.First().upper;
            var m = r.First().middle;
            var l = r.First().lower;
             
            Log.console("PRICE: " + p + " sma: " + s.Last());

            Log.console("PRICE: " + p + " UPPER: " + u + " MID " + m + " LOW " + l);

            if (p >= (decimal)l)
                this.agent.openNow(ExchangeOrder.SIDE.LONG, 1, "BUYNOW", ExchangeOrder.FLAGS.EMPTY, this.ticks, -this.ticks);

        }
    }
}
