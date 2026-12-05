using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cramos.Strategies.Models.Example;
using Cramos.Strategies.Models.Repository;

namespace Cramos.Strategies.Strategies
{
    public class LongTPSLStrat : RemotableStrategyLogic
    {

     

        [Var]
        public decimal tpticks { get; set; } = 2;
        [Var]
        public decimal slticks { get; set; } = 2;
        [Var]
        public decimal size { get; set; } = 60;
        [Var]
        public decimal threshold { get; set; } = 0.5m;
        [Var]
        public decimal timehorizon { get; set; } =1000;


        public override EXU.TYPE feeds => EXU.TYPE.TRADE;
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS | IStrategy.FLAGS.VERBOSE;

    //    private LongTPSLTopModel mm;

        public LongTPSLStrat() : base()
        {

        }
        public LongTPSLStrat(Params pParameters) : base(pParameters, new AtomicTradingAgent())
        {

        }

        public override void init()
        {
   //         this.mm = this.allocateModel("LongTPSLTopModel", new LongTPSLTopModel(this.timehorizon,this.tpticks, this.slticks));
        }

        public override void callback(Asset pAsset, Instrument i, EXU pUpdate)
        {     

            if (this.isBusy || this.haveLongPosition)
                return;
        
      /*      if (this.mm.result!=null && this.mm.result.Value.prediction>=(double)threshold)
                this.agent.openNow(ExchangeOrder.SIDE.LONG, 1, "BUYNOW", ExchangeOrder.FLAGS.EMPTY, this.tpticks, -this.slticks);*/
            
        }
    }
}
