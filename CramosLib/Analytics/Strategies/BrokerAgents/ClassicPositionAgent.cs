using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    /*
    public class ClassicPositionAgent : BrokerAgent
    {
        protected Decimal size;
        protected Decimal? profit;
        protected Decimal? stop;
        protected ExchangeOrder.DIRECTION direction;

        public ClassicPositionAgent() : base()
        {
        }


        public override void orderUpdated(string label, ExchangeOrder pOld, ExchangeOrder pNew)
        {
            //using (crono.start("TFIll"))
            if (label == "FillPosition")
            {
                if (pNew.isClosed)
                {
                    if (this.profit.HasValue)
                        this.takeprofit(this.profit.Value, this.size, null);

                    if (this.stop.HasValue)
                        this.stoploss(this.stop.Value, this.size, null);
                }
            }

            //using (crono.start("TP"))
            if (label == "TP")
            {
#if !RELEASE
                Log.debug("AGENT", "Hit Takeprofit at price (" + pNew.price + "), cleaning up");
#endif
                this.cancel("SL");
            }

            //using (crono.start("SL"))
            if (label == "SL")
            {
#if !RELEASE
                Log.debug("AGENT", "Hit stoploss at price (" + pNew.price + "), cleaning up");
#endif
                this.cancel("TP");
            }

            if (label == null && pNew.isCanceled)
                this.cancelAll();

            //using (crono.start("OUPDEXEC"))
            this.execute();
        }


        public void open(Decimal? pPrice, Decimal? pProfitInBasePoints, Decimal? pLossInBasePoints, Decimal? pSize, ExchangeOrder.DIRECTION pDirection)
        {
            this.clean();

            this.size = pSize.Value;// this.asset.price;
            this.profit = pProfitInBasePoints; // (pProfitInBasePoints ?? (Decimal)this.parameters.takeprofit.First());
            this.stop = pLossInBasePoints; // (pLossInBasePoints ?? (Decimal)this.parameters.stoploss.First());
     
            var label = "FillPosition";
       
            if (pDirection == ExchangeOrder.DIRECTION.LONG) {
                if (pPrice.HasValue == false)
                    buyNow(size, label, ExchangeOrder.FLAGS.EMPTY, pProfitInBasePoints, pLossInBasePoints);
                else
                    buyAt(pPrice.Value, size, label, ExchangeOrder.FLAGS.EMPTY, pProfitInBasePoints, pLossInBasePoints);
            } else {
                if (pPrice.HasValue == false)
                    sellNow(size, label, ExchangeOrder.FLAGS.EMPTY, pProfitInBasePoints, pLossInBasePoints);
                else
                    sellAt(pPrice.Value, size, label, ExchangeOrder.FLAGS.EMPTY, pProfitInBasePoints, pLossInBasePoints);
            }

        }        
    }*/
}
