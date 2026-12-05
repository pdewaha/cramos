using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class AtomicTradingAgent : BrokerAgent
    {
     
        protected ExchangeOrder.DIRECTION direction;

        public AtomicTradingAgent() : base()
        {
        }

        public void openLong(Decimal? pPrice, Decimal? pProfitInBasePoints, Decimal? pLossInBasePoints, Decimal? pSize)
        {
             this.execute(ExchangeOrder.SIDE.LONG, pPrice, pProfitInBasePoints, pLossInBasePoints, pSize, ExchangeOrder.DIRECTION.OPEN);            
        }

        public void closeLong(Decimal? pPrice, Decimal? pProfitInBasePoints, Decimal? pLossInBasePoints, Decimal? pSize)
        {
            this.execute(ExchangeOrder.SIDE.LONG, pPrice, pProfitInBasePoints, pLossInBasePoints, pSize, ExchangeOrder.DIRECTION.CLOSE);
        }

        public void openShort(Decimal? pPrice, Decimal? pProfitInBasePoints, Decimal? pLossInBasePoints, Decimal? pSize)
        {
            this.execute(ExchangeOrder.SIDE.SHORT, pPrice, pProfitInBasePoints, pLossInBasePoints, pSize, ExchangeOrder.DIRECTION.OPEN);
        }

        public void closeShort(Decimal? pPrice, Decimal? pProfitInBasePoints, Decimal? pLossInBasePoints, Decimal? pSize)
        {
            this.execute(ExchangeOrder.SIDE.SHORT, pPrice, pProfitInBasePoints, pLossInBasePoints, pSize, ExchangeOrder.DIRECTION.CLOSE);

        }
        private void execute(ExchangeOrder.SIDE pSide, Decimal? pPrice, Decimal? pProfitInBasePoints, Decimal? pLossInBasePoints, Decimal? pSize, ExchangeOrder.DIRECTION pDirection)
        {
            this.clean();

            var label = "WrappedOrder";

            if (pDirection == ExchangeOrder.DIRECTION.OPEN)
            {
                if (pPrice.HasValue == false)
                    openNow(pSide, pSize.Value, label, ExchangeOrder.FLAGS.EMPTY, pProfitInBasePoints, pLossInBasePoints);
                else
                    openAt(pSide, pPrice.Value, pSize.Value, label, ExchangeOrder.FLAGS.EMPTY, pProfitInBasePoints, pLossInBasePoints);
            }
            else
            {
                if (pPrice.HasValue == false)
                    closeNow(pSide, pSize.Value, label, ExchangeOrder.FLAGS.EMPTY, pProfitInBasePoints, pLossInBasePoints);
                else
                    closeAt(pSide, pPrice.Value, pSize.Value, label, ExchangeOrder.FLAGS.EMPTY, pProfitInBasePoints, pLossInBasePoints);
            }

        }

    }
}
