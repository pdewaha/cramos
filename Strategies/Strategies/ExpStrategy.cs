using Cramos.Strategies.Models;
using Cramos.Strategies.Models.Example;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TorchSharp.Modules;

namespace Cramos.Strategies.Strategies
{


    public class ExpStrategy : RemotableStrategyLogic
    {
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.MUTEIFRELEASE;
        public override EXU.TYPE feeds => Feed.ALL_BUT_NOOB;
        public override EXU.TYPE triggers => EXU.TYPE.TRADE;


        [Var]
        private int ticks = 3;

        public ExpStrategy() : base()
        {
            
        }

        public ExpStrategy(Params pParameters) : base(pParameters, new AtomicTradingAgent())
        {

        }

        private ExpModel expmodel;

        public override void init()
        {
            base.init();
            LogBook.Enable();
             
        }
        /*
        int preds, longs, shorts, longfail, shortfail, longwin, shortwin;
        string state;
        decimal price;

        private void profile(Asset pAsset, EXU pUpdate)
        {

            if (state=="long" && pAsset.price != price)
            {
                if (pAsset.price < price)
                    longfail++;
                else
                    longwin++;

                state = null;
            }
            if (state == "short" && pAsset.price != price)
            {
                if (pAsset.price > price)
                    shortfail++;
                else
                    shortwin++;

                state = null;
            }

            if (this.expmodel.result.HasValue)
            {
                preds++;
                if (this.expmodel.result.Value.prediction > 2 && state==null)
                {
                    longs++;

                    if (state == null)
                    {
                        state = "long";
                        price = pAsset.price;
                    }
                }

                if (this.expmodel.result.Value.prediction < 2 && state==null)
                {
                    shorts++;

                    if (state == null)
                    {
                        state = "short";
                        price = pAsset.price;
                    }

                }
            }


        }*/

        public override void close()
        {
      //      Log.info("STAT", "Preds " + preds + " longs " + longs + " shorts " + shorts+ " longwin "+longwin+" longfail " + longfail+" shortwin "+shortwin+" shortfail "+shortfail);

            base.close();
        }
        public override void callback(Asset pAsset, Instrument i, EXU pUpdate)
        {

         //   this.profile(pAsset, pUpdate);

 

            LogBook.entry.price = pUpdate.price;
            if (this.isBusy || this.haveLongPosition)
                return; 
 
            //            Log.console("ExpModel result: "+pUpdate.getArrivalTime().ms()+">" + this.expmodel.result?.prediction);
             
            LogBook.entry.prediction = this.expmodel.result.HasValue ? this.expmodel.result.Value.prediction : double.NaN;
            LogBook.entry.probability = this.expmodel.result.HasValue ? this.expmodel.result.Value.certainty : double.NaN;

            
            if (this.expmodel.result.HasValue && this.expmodel.result.Value.prediction >= 3)
            {
                this.agent.openNow(ExchangeOrder.SIDE.LONG, 1, "BUYNOW", ExchangeOrder.FLAGS.EMPTY, this.ticks, -this.ticks);
                LogBook.entry.clientorder = "Long (TP:"+this.ticks+", SL:"+(-this.ticks)+")";
            }
        }
    }
}
