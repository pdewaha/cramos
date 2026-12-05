using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cramos.Strategies.Models.Example;

namespace Cramos.Strategies.Strategies
{
    public class ToolyStrategy : RemotableStrategyLogic
    {

        /**
         * 
         * RandomStrategy => Trade randomly with gain as variable
         * FoolyStrategy => basic strategy which uses some SMA, as a simple baseline beyond random
         * MoolyStrategy => basic strategy which uses some SMA delegated to a model
         * ToolyStrategy => naive strategy which uses some SMA to find deviation & normalize result to decide trade 
         * 
         */

        [Var]
        public decimal ticks { get; set; } = 2;

        [Var]
        public decimal lookback { get; set; } = 60;

        [Var]
        public decimal deviation { get; set; } = 0.1m;


        public override EXU.TYPE feeds => EXU.TYPE.TRADE;
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS | IStrategy.FLAGS.VERBOSE;

        private ToolyModel tm;

        public ToolyStrategy() : base()
        {

        }
        public ToolyStrategy(Params pParameters) : base(pParameters, new AtomicTradingAgent())
        {

        }

        public override void init()
        {
            //this.tm = this.allocateModel("ToolyModel", new ToolyModel((double)this.lookback, (double)this.deviation));
        }

        public override void callback(Asset pAsset, Instrument i, EXU pUpdate)
        {     

            if (this.isBusy || this.haveLongPosition)
                return;
        
            if (this.tm.result==1)
                this.agent.openNow(ExchangeOrder.SIDE.LONG, 1, "BUYNOW", ExchangeOrder.FLAGS.EMPTY, this.ticks, -this.ticks);
            
        }
    }
}
