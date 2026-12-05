using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    [Table("exchangeorder")] 
    public class ExchangeOrder
    {
 
        [Flags]
        public enum FLAGS
        {
            EMPTY       = 0, 
            REDUCE_ONLY = 1 << 0,
            IOC         = 1 << 1,
        }

        
        public enum SIDE
        {
            LONG = 1,
            SHORT = -1
        }
        public enum DIRECTION
        {
            OPEN = 1,
            CLOSE = -1                
        }

        public enum TYPE
        {
            MARKET, LIMIT, TAKEPROFIT, STOPLOSS, MOVING_STOPLOSS
        };

        public enum STATE
        {
           OPEN, CLOSED, FILLED, PARTIALLYFILLED, CANCELED
        };

        [ExplicitKey]
        public string id { get; set; }
        public string account { get; set; }
        public long asset { get; set; }        
        public DateTimeOffset updated { get; set; }
        public DateTimeOffset created { get; set; }
        public TYPE type { get; set; }
        public STATE state { get; set; }
        public DIRECTION direction { get; set; } // buy & sell
        public SIDE side { get; set; } // long or short position hedge
        public decimal? price { get; set; }
        public decimal? size { get; set; }
        public decimal remaining { get; set; }
        public FLAGS flags { get; set; }
        public decimal? fees { get; set; }
        public string cid { get; set;  } //client id

       
        public ExchangeOrder()
        {
            this.updated = Cramos.Now();
            this.created = Cramos.Now();
        }

 

        public bool isReducing() => this.direction == ExchangeOrder.DIRECTION.CLOSE;

        public FLAGS getFlags()
        {
            return ((FLAGS)this.flags);
        }

        public bool hasFlag(FLAGS pFlag)
        {
            return ((FLAGS)this.flags).HasFlag(pFlag);
        }
         
     

        public Asset getAsset()
        {
            return Cramos.get().getAsset(this.asset);
        }
         
        

        [Computed] 
        public bool isClosed => this.state == STATE.CLOSED || this.state== STATE.FILLED || this.state==STATE.CANCELED;
      
        [Computed]
        public bool isLong => this.side == SIDE.LONG;

        [Computed]
        public bool isShort => this.side == SIDE.SHORT;


        public override string ToString()
        {
            return (((ExchangeOrder.DIRECTION) this.direction).ToString() + " using "+((ExchangeOrder.TYPE)this.type).ToString() + " at size (" + this.size.R() + ") " + ((this.price??0)+" price")).Trim();

        }
    }

    
}
