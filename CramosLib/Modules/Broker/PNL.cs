using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    [Table("pnl")]
    public class PNL
    {
        public long runid { get; set; }
        public long asset { get; set; }
        public string account { get; set; }
        public DateTimeOffset created { get; set; }
        public decimal leverage { get; set; }        
        public bool wrapup { get; set; }
        public int side { get; set; }
        public decimal size { get; set; }
        public decimal maxdrawdown { get; set; }
        public decimal price { get; set;  }
        public decimal pnl { get; set; }
        public decimal maxcost { get; set; }
        public decimal fees { get; set; }
        public decimal unrealized { get; set; }


        public PNL()
        {

        }

        public PNL(long pRunID, Asset pAsset)
        {
            this.runid = pRunID;
            this.asset = pAsset.id;
            this.account = Cramos.get().getAccount();
        }

        public override string ToString()
        {
            return (this.wrapup ? "WrapUp " :"")+"PNL ("+pnl.R(4)+"), FEES (" + (fees).R(4) + ") @ PRICE (" + price.R(4) + ") WITH SIZE (" + size + ")";
        }

        [Computed]
        public bool wasLong => this.side == (int)ExchangeOrder.DIRECTION.OPEN;
        [Computed]
        public bool wasShort => this.side == (int)ExchangeOrder.DIRECTION.CLOSE;

        public ExchangeOrder.DIRECTION getDirection()
        {
            return (ExchangeOrder.DIRECTION)this.side;
        }

        public void fillMatrix(Matrix pM)
        {
            var asset = Cramos.get().getAsset(this.asset);

            pM.add("XCHG", asset.getExchange().ToString(), -1);
            pM.add("Asset", asset.coin);
            pM.add("Quote", asset.quote);
            pM.add("Type", this.getDirection() == ExchangeOrder.DIRECTION.OPEN ? "LONG" : "SHORT", 8);
            pM.add("PNL", this.pnl.R(8), 9);
            pM.add("Price", this.price.R(8), 12);
            pM.add("Size", this.size.R(), 10);
            pM.add("Maxcost", this.maxcost.R());
            pM.add("Maxdrawdown", this.maxdrawdown.R());
            pM.add("Fees", this.fees.R(8));
            pM.add("Leverage", this.leverage.R());
            pM.add("Unrealized", this.unrealized.R(8));
        }
    }
}
