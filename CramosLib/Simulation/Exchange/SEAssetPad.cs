using Cramos.Framework.Simulation.Exchange;
using CryptoExchange.Net;
using System;
using static Cramos.SimExchange;
namespace Cramos
{
    public class SEAssetPad
    {
   
        public SIDE side;
        public decimal size;
        public decimal entryprice;
        public Asset asset;

        public new List<SimExchangeOrder> orders;
        public new IEnumerable<SimExchangeOrder> rorders => orders.OrderByDescending(x=>x.price);

        public SEAssetPad(Asset pAsset, SIDE pSide)
        {
            this.asset = pAsset;
            this.side = pSide;
            this.orders = new List<SimExchangeOrder>();           
        }

        public void post(SimExchangeOrder pOrder)
        {
            this.orders.Add(pOrder);
            this.orders = this.orders.OrderBy(x => x.price).ToList();
        }

        public void filterOrders(IEnumerable<string> pFilters)
        {            
            this.orders = new List<SimExchangeOrder>(this.orders.Where(x => pFilters.Contains(x.id) == false));
        }

        public Action bookOrder(SEAssetPad pPad, OrderUpdate pOrder)
        { 
            /*
            if (pOrder.price == 3.949m)
            {
                var stop=true;
            }
            */
            var isReduce = (this.side == SIDE.LONG && pOrder.isShort) || (this.side == SIDE.SHORT && pOrder.isLong);

            if (isReduce)
            {
                this.size -= pOrder.filledsize.Value;

            }
            else
            {

                try
                {
                    //Log.console("PAD registering at current size before order ("+this.size+") having ("+this.orders.Count()+") orders count" + pOrder);

                    var newSize = this.size + pOrder.filledsize.Value;
                   
                    var ep = this.entryprice;
                    
                    this.entryprice = ((this.entryprice * this.size) + (pOrder.averageprice.Value * pOrder.filledsize.Value)) / newSize;

//                    Log.debug("MEDS", "GOING LONG: SIZE [" + this.size + "] new SIZE [" + newSize + "] EntryPrice [" + ep + "] Now [" + this.entryprice + "] at order average price ["+pOrder.averageprice+"]");

                    this.size = newSize;

                } catch (Exception e)
                {
                    Log.error("SEM", "Error during booking Order ("+e.Message+")",e);
                }

                    
            }

            pOrder.order.state = ExchangeOrder.STATE.FILLED;

            var so = (pOrder.order as SimExchangeOrder);

            return so.fillAction != null ? () => { so.fillAction(so); } : null;                
        }

    }
}

