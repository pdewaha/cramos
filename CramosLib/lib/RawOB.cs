using Bybit.Net.Objects.Models.CopyTrading;
using MemoryPack;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    [MemoryPackable]
    public partial class RawOBEntry
    {
        public double price;
        public double amount;

        public override string ToString()
        {
            return "P: "+price.R(6)+" A:" + amount.R(6);
        }
    }

    [MemoryPackable]
    public partial class RawOB
    {
      
        public RawOBEntry[] asks { get; set; }
        public RawOBEntry[] bids { get; set; }  

        [MemoryPackConstructor]
        public RawOB()
        {            
        }

        public RawOB((double p, double a)[] pAsks, (double p, double a)[] pBids)
        {
            this.asks = pAsks.Select(x=>new RawOBEntry() { price = x.p, amount = x.a }).ToArray();
            this.bids = pBids.Select(x => new RawOBEntry() { price = x.p, amount = x.a }).ToArray();            
        }

      

        public void dump()
        {
            var matrix = new Matrix();

            foreach (var item in this.asks.OrderByDescending(x=>x.price))
            {
                matrix.add("SIDE", "ASK");
                matrix.add("PRICE", item.price.R(6));
                matrix.add("AMOUNT", item.amount.R(6));
            }

            matrix.add("SIDE", "-");
            matrix.add("PRICE", "-");
            matrix.add("AMOUNT", "-");

            foreach (var item in this.bids.OrderByDescending(x=>x.price))
            {
                matrix.add("SIDE", "BID");
                matrix.add("PRICE", item.price.R(6));
                matrix.add("AMOUNT", item.amount.R(6));
            }

            matrix.printVertical(x => Log.console(x, false));
        } 
    }
}
