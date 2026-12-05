using MemoryPack;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    [MemoryPackable]
    public partial class quote
    {
        public DateTimeOffset datetime;
        public double askPrice;
        public double askAmount;

        public double bidPrice;
        public double bidAmount;

        [MemoryPackIgnore]
        public double spread => this.askPrice - this.bidPrice;
        [MemoryPackIgnore]
        public double midprice => (this.askPrice + this.bidPrice) / 2d;


        [MemoryPackIgnore]
        public double microPrice
        {
            get
            {
                var total = this.askAmount + this.bidAmount;

                return (this.askPrice * (this.askAmount / total)) + (this.bidPrice * (this.bidAmount / total));
            }
        }

        public override string ToString()
        {
            return "Ask: " + this.askPrice.R(6) + " AskSize: " + this.askAmount + "  Bid: " + this.bidPrice.R(6) + "  BidSize: " + this.bidAmount;
        }

    }
}
