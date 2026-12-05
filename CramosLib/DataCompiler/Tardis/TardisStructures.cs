using CsvHelper.Configuration.Attributes;
using MemoryPack;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Cramos
{
    abstract public class TardisCSVEntry /*: IComparer*/
    {
        [Ignore]
        [MemoryPackIgnore]
        public long sequence { get; set; }

        virtual public string exchange { get; set; }
        virtual public long timestamp { get; set; }

        virtual public long local_timestamp { get; set; }

        virtual public string symbol { get; set; }

        public DateTimeOffset getTimestamp()
        {
            return Utils.microsecondsToTS(this.timestamp);
        }

        public DateTimeOffset getLocalTimestamp()
        {
            return Utils.microsecondsToTS(this.local_timestamp);
        }

        public long getDelay()
        {
            return (long)(this.local_timestamp - this.timestamp);
        }

        

        public virtual EXU ToEXU(Asset pAsset)
        {
            return new EXU()
            {
                /*delay = this.getDelay(),
                datetime = this.getTimestamp(),*/
                asset = pAsset.id,
            };
        }
    }

    [MemoryPackable]
    public partial class TardisCSVDerivativeTicker : TardisCSVEntry
    {
         
        [MemoryPackConstructor]
        public TardisCSVDerivativeTicker()
        {

        }

        override public string exchange { get; set; }
        override public string symbol { get; set; }
        override public long timestamp { get; set; }
        override public long local_timestamp { get; set; }
        public long? funding_timestamp { get; set; }
        public decimal? funding_rate { get; set; }
        public decimal? predicted_funding_rate { get; set; }
        public decimal? open_interest { get; set; }
        public decimal? last_price { get; set; }
        public decimal? index_price { get; set; }
        public decimal? mark_price { get; set; }

        public override EXU ToEXU(Asset pAsset)
        {
            if (this.funding_rate.HasValue == false || this.funding_timestamp.HasValue == false || this.predicted_funding_rate.HasValue == false)
                return null;

            if (this.index_price.HasValue == false || this.last_price.HasValue == false || this.mark_price.HasValue == false || this.open_interest.HasValue == false)
                return null;

            var exu = base.ToEXU(pAsset);
            //exu.type = EXU.TYPE.FUNDINGFEE;
            //exu.fundingRate = (double)funding_rate;
            exu.openInterest = (double)open_interest;
            //exu.markPrice = (double)mark_price;
            //exu.indexPrice = (double)index_price;

            return exu;
        }
    }

    [MemoryPackable]
    public partial class TardisCSVLiquidations : TardisCSVEntry
    {
        override public string exchange { get; set; }
        override public string symbol { get; set; }
        override public long timestamp { get; set; }
        override public long local_timestamp { get; set; }
        public string id { get; set; }
        public string side { get; set; }
        public decimal price { get; set; }
        public decimal amount { get; set; }

        [MemoryPackConstructor]
        public TardisCSVLiquidations()
        {

        }
        public Guid getID()
        {
            if (this.id == null || this.id.Length == 0)
                return Guid.Empty;

            Regex validateUUIDRegex = new Regex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-5][0-9a-f]{3}-[089ab][0-9a-f]{3}-[0-9a-f]{12}$");

            if (validateUUIDRegex.IsMatch(this.id))
                return Guid.Parse(id); // check if guid todo, or long, then different

            if (Utils.isNumeric(this.id))
                return GuidHelper.ToGuid(long.Parse(this.id));

            return Guid.Empty;
        }

        public override EXU ToEXU(Asset pAsset)
        {
            var exu = base.ToEXU(pAsset);
         /*   exu.type = EXU.TYPE.LIQUIDATION;
            exu.price = (double)this.price;
            exu.size = (double)(this.side == "sell" ? -this.amount : this.amount);
            exu.side = this.side == "sell" ? EXU.SIDE.SELL : EXU.SIDE.BUY;*/

            return exu;
        }
    }

    [MemoryPackable]
    public partial class TardisCSVTrades : TardisCSVEntry
    {
        override public string exchange { get; set; }
        override public string symbol { get; set; }
        override public long timestamp { get; set; }
        override public long local_timestamp { get; set; }
        public string id { get; set; }
        public string side { get; set; }
        public double price { get; set; }
        public double amount { get; set; }

        [MemoryPackConstructor]
        public TardisCSVTrades()
        {

        }

        public Guid getID()
        {
            try
            {
                Regex validateUUIDRegex = new Regex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-5][0-9a-f]{3}-[089ab][0-9a-f]{3}-[0-9a-f]{12}$");

                if (validateUUIDRegex.IsMatch(this.id))
                    return Guid.Parse(id); // check if guid todo, or long, then different

                return GuidHelper.ToGuid(long.Parse(this.id));
            }
            catch (Exception e)
            {
                var h = true;
            }

            return Guid.Empty;
        }

        public override EXU ToEXU(Asset pAsset)
        {
            var exu = base.ToEXU(pAsset);
            exu.type = EXU.TYPE.TRADE;/*
            exu.price = this.price;
            exu.side = (this.side == "sell" ? EXU.SIDE.SELL : EXU.SIDE.BUY);
            exu.size = this.side == "sell" ? -this.amount : this.amount;
            */
            return exu;
        }
    }

    [MemoryPackable]

    public partial class TardisCSVQuotes : TardisCSVEntry
    {
        //exchange,symbol,timestamp,local_timestamp,is_snapshot,side,price,amount
        override public string exchange { get; set; }
        override public string symbol { get; set; }
        override public long timestamp { get; set; }
        override public long local_timestamp { get; set; }
        public double ask_amount { get; set; }
        public double ask_price { get; set; }
        public double bid_price { get; set; }
        public double bid_amount { get; set; }

        [MemoryPackConstructor]
        public TardisCSVQuotes()
        {

        }

        public override EXU ToEXU(Asset pAsset)
        {
            var exu = base.ToEXU(pAsset);
            exu.type = EXU.TYPE.MBP1;
            /*
            exu.askSize = this.ask_amount;
            exu.askPrice = this.ask_price;
            exu.bidSize = this.bid_amount;
            exu.bidPrice = this.bid_price;
            */
            return exu;
        }
    }


    [MemoryPackable]

    public partial class TardisCSVDisconnect : TardisCSVEntry
    {
        //exchange,symbol,timestamp,local_timestamp,is_snapshot,side,price,amount
        override public string exchange { get; set; }
        override public string symbol { get; set; }
        override public long timestamp { get; set; }
        override public long local_timestamp { get; set; }
        
        [MemoryPackConstructor]
        public TardisCSVDisconnect()
        {

        }

        public override EXU ToEXU(Asset pAsset)
        {
            var exu = base.ToEXU(pAsset);
            exu.type = EXU.TYPE.MBP1;           
            return exu;
        }
    }

    [MemoryPackable]
    public partial class TardisCSVOrderbook : TardisCSVEntry
    {
        //exchange,symbol,timestamp,local_timestamp,is_snapshot,side,price,amount
        override public string exchange { get; set; }
        override public string symbol { get; set; }
        override public long timestamp { get; set; }
        override public long local_timestamp { get; set; }
        public bool is_snapshot { get; set; }
        public string side { get; set; }
        public double price { get; set; }
        public double amount { get; set; }

        [MemoryPackConstructor]
        public TardisCSVOrderbook()
        {

        }

        public override EXU ToEXU(Asset pAsset)
        {
            var exu = base.ToEXU(pAsset);
//            exu.type = this.is_snapshot ? EXU.TYPE.OB_SNAPSHOT : EXU.TYPE.MOB;
            /*
            exu.price = this.price;
            exu.side = (this.side == "ask" ? EXU.SIDE.SELL : EXU.SIDE.BUY);
            exu.size = this.amount;
            exu.askPrice = double.NaN;
            exu.askSize = double.NaN;
            exu.bidPrice = double.NaN;
            exu.bidSize = double.NaN;
            */
            return exu;
        }
    }
}
