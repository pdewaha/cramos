using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Framework.Simulation.Exchange
{
    public class SimExchangeOrder : ExchangeOrder
    {
        public SimExchangeOrder() : base()
        {

        }

        public SimExchangeOrder clone()
        {
            return new SimExchangeOrder()
            {
                id = this.id,
                account = this.account,
                asset = this.asset,
                //rid = this.rid,
                fees = this.fees,
                created = this.created,
                direction = this.direction,
                flags = this.flags,
                //          hint = this.hint,
                //trailingstop = this.trailingstop,
                price = this.price,
                remaining = this.remaining,
                size = this.size,
                state = this.state,
                type = this.type,
                updated = this.updated,
                side = this.side,
                orderGroupTag = this.orderGroupTag,
                cid = this.cid,
                fillAction = this.fillAction
                
                //sl = this.sl,
                //tp = this.tp                
            };
        }

        public Action<SimExchangeOrder> fillAction;
        public OrderUpdate update { get; set; }
        public string orderGroupTag {  get; set; }

    }
}
