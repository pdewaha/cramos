using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    public class BrokerUpdate : AssetTypeUpdate
    {

        public ExchangeOrder order;

        public decimal? price { get; set; }
        public decimal? size { get; set; }
        public decimal? remainingsize { get; set; }

        public string rid { get; set; }

        public PNL pnl { get; set; }

        public BrokerUpdate(Asset pAsset, ExchangeOrder pOrder, decimal? pPrice, decimal pSize, decimal? pRemaining, string pAccount, PNL pPNL) : base(pOrder.updated, pAsset.id, pAccount)
        {
            this.rid = pOrder.id;
            this.order = pOrder;
            this.price = pPrice;
            this.size = pSize;
            this.remainingsize = pRemaining;
            this.pnl = pPNL;
        }


    }
}
