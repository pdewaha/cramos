using CsvHelper.Configuration.Attributes;
using Dapper.Contrib.Extensions;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    [Table("orderupdate")]
    public class OrderUpdate : AssetTypeUpdate, ifSpoolable
    {
        public ExchangeOrder.TYPE type => order.type;
        public ExchangeOrder.STATE state => order.state;
        public ExchangeOrder.DIRECTION direction => order.direction;
        public ExchangeOrder.FLAGS flags => order.flags;
        public ExchangeOrder.SIDE side => order.side;

        public string rid => this.order.id;
        public decimal? price => order.price;
        public decimal? size => order.size;
        public decimal? remainingsize { get; set; }      
        public decimal? filledsize { get; set; } 
        public decimal? averageprice { get; set; }
        public decimal fees { get; set; }

        [Ignore]
        public ExchangeOrder order { get; set; }

        public OrderUpdate() : base()
        {   
        }

        public OrderUpdate(ExchangeOrder pOrder, DateTimeOffset pTime) : base(pOrder.updated, pOrder.asset, pOrder.account)
        {
            this.order = pOrder;
            this.account = pOrder.account;
            this.datetime = pTime;
        }

        [Computed]
        public bool isLong => this.direction == ExchangeOrder.DIRECTION.OPEN;
        [Computed]
        public bool isShort => this.direction == ExchangeOrder.DIRECTION.CLOSE;
        [Computed]
        public bool isClosed => this.order.isClosed;

          
         public override string ToString()
        {
            return (this.direction).ToString() + " using "+(this.type).ToString() + " at size (" + this.size.R() + ") || filled ("+ this.filledsize + ")" + (this.price.HasValue? this.price+" price" : "")+" in state ("+this.state+")";

        }
    }
}
