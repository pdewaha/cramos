using Databento.Client.Models;
using MemoryPack;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualBasic;
using Npgsql.Replication;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Drawing.Imaging;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Text;
using System.Threading.Tasks;
using Terminal.Gui;

namespace Cramos
{
    [MemoryPackable]
    [StructLayout(LayoutKind.Explicit)]
    public partial class EXU  
    {
        public enum InstrumentClass : byte
        {
            //
            // Summary:
            //     Unknown or undefined instrument class
            Unknown = 0,
            //
            // Summary:
            //     A bond
            Bond = 66,
            //
            // Summary:
            //     A call option
            Call = 67,
            //
            // Summary:
            //     A future
            Future = 70,
            //
            // Summary:
            //     A stock
            Stock = 75,
            //
            // Summary:
            //     A spread composed of multiple instrument classes
            MixedSpread = 77,
            //
            // Summary:
            //     A put option
            Put = 80,
            //
            // Summary:
            //     A spread composed of futures
            FutureSpread = 83,
            //
            // Summary:
            //     A spread composed of options
            OptionSpread = 84,
            //
            // Summary:
            //     A foreign exchange spot
            FxSpot = 88,
            //
            // Summary:
            //     A commodity being traded for immediate delivery
            CommoditySpot = 89
        }

        public enum SecurityUpdateAction : byte
        {
            Add = (byte)'A',
            Modify = (byte)'M',
            Delete = (byte)'D'
        }
        public enum SIDE : byte
        {
            Ask = 65,
            Bid = 66,
            None = 78
        }

        [Flags]
        public enum TYPE : byte
        {
            Default = 0,      // 0000 0000
            NONE = 1 << 0, // 0000 0001 (1)
            STATISTICS = 1 << 1, // 0000 0010 (2)
            TRADE = 1 << 2, // 0000 0100 (4)
            MBP1 = 1 << 3, // 0000 1000 (8)
            MOB = 1 << 4, // 0001 0000 (16)
            STATUS = 1 << 5, // 0010 0000 (32)
            DEFINITIONS = 1 << 6, // 0100 0000 (64)
        }


        public static int typeToIndex(TYPE pT) => BitOperations.Log2((byte)pT);
        public static List<TYPE> GetIndividualFlags(TYPE pType)
        {
            return Enum.GetValues(typeof(TYPE))
                       .Cast<TYPE>()
                       .Where(val => IsSingleBitSet((byte)pType))
                       .ToList();
        }

        private static bool IsSingleBitSet(byte value)
        {
            // A value has exactly one bit set if it's > 0 
            // and (x & (x - 1)) == 0.
            return value > 0 && (value & (value - 1)) == 0;
        }

        public enum Status : byte
        {
            None = 0 ,//	No change.
            PreOpen=1	,//The instrument is in a pre-open period.
            PreCross=2	,//The instrument is in a pre-cross period.
            Quoting=3	,//The instrument is quoting but not trading.
            Cross=4	,//The instrument is in a cross/auction.
            Rotation=5	,//The instrument is being opened through a trading rotation.
            NewPriceIndication=6	,//A new price indication is available for the instrument.
            Trading =7	,//The instrument is trading.
            Halt    =8	,//Trading in the instrument has been halted.
            Pause   =9	,//Trading in the instrument has been paused.
            Suspend =10	,//Trading in the instrument has been suspended.
            PreClose =  11,//	The instrument is in a pre-close period.
            Close   =12,//	Trading in the instrument has closed.
            PostClose = 13,//	The instrument is in a post-close period.
            ShortSellRestrictionChange	=14,//	A change in short-selling restrictions.
            NotAvailableForTrading =  15	,//The instrument is not available for trading, either trading has closed or been halted.
        }

        public enum Action : byte
        {
            Modify = (byte)'M',
            Trade = (byte)'T',
            Fill = (byte)'F',
            Cancel = (byte)'C',
            Add = (byte)'A',
            Clear = (byte)'R',
            None = (byte)'N'
        }


        // ------------------------------------------------------
        // COMMON HEADER (Offsets 0-31)
        // ------------------------------------------------------
        [FieldOffset(0)] public ulong id;              // 0-7: Sequence or order ID
        [FieldOffset(8)] public long serverTS;         // 8-15: matching engine nanoseconds
        [FieldOffset(16)] public long clientTS;        // 16-23: receive nanoseconds

        [FieldOffset(24)] public uint instrument;      // 24-27: publisher instrument ID
        [FieldOffset(28)] public ushort publisherid;   // 28-29
        [FieldOffset(30)] public ushort flags;         // 30-31

        // ------------------------------------------------------
        // METADATA (Small enums packed into alignment gaps)
        // ------------------------------------------------------
        [FieldOffset(32)] public TYPE type;            // 32
        [FieldOffset(33)] public Action action;        // 33
        [FieldOffset(34)] public SIDE side;            // 34
        [FieldOffset(35)] public Status status;        // 35
        [FieldOffset(36)] public int delay;            // 36-39

        // ------------------------------------------------------
        // UNION SECTION (Offsets 40-79)
        // ------------------------------------------------------

        // VIEW 1: Order / Trade / MBO
        [FieldOffset(40)] public ulong orderid;        // 40-47
        [FieldOffset(48)] public double price;         // 48-55
        [FieldOffset(56)] public double openInterest;  // 56-63
        [FieldOffset(64)] public uint size;            // 64-67

        // VIEW 2: Quote / MBP1
        [FieldOffset(40)] public double bidPrice;      // 40-47
        [FieldOffset(48)] public double askPrice;      // 48-55
        [FieldOffset(56)] public uint bidSize;         // 56-59
        [FieldOffset(60)] public uint askSize;         // 60-63
        [FieldOffset(64)] public uint bidCount;        // 64-67
        [FieldOffset(68)] public uint askCount;        // 68-71
        [FieldOffset(72)] public byte depth;           // 72

        // VIEW 3: Definition Update
        [FieldOffset(40)] public double limitUp;       // 40-47
        [FieldOffset(48)] public double limitDown;     // 48-55
        [FieldOffset(56)] public long expiration;      // 56-63
        [FieldOffset(64)] public int multiplier;       // 64-67
        [FieldOffset(68)] public int minLotSize;       // 68-71
        [FieldOffset(72)] public SecurityUpdateAction updateAction; // 72
        [FieldOffset(73)] public InstrumentClass instrumentClass;   // 73
        [FieldOffset(74)] public ulong symbolEncoded;

        [FieldOffset(82)]
        [MemoryPackIgnore]
        public long asset;

        // Helper properties
        /*[MemoryPackIgnore]
        public decimal PriceDecimal => price / 1_000_000_000m;*/
        
        [MemoryPackIgnore]
        public string RawSymbol => Utils.decodeTickerSymbol(symbolEncoded);

        [MemoryPackIgnore]
        public DateTimeOffset serverDateTime => this.serverTS.FromNanos();

        [MemoryPackIgnore]
        public DateTimeOffset clientDateTime => this.clientTS.FromNanos();

        [MemoryPackIgnore]
        public bool isTrade => this.type == EXU.TYPE.TRADE || (this.type == EXU.TYPE.MOB && this.action == Action.Trade) || (this.type == EXU.TYPE.MBP1 && this.action == Action.Trade);
        public bool isMBP1 => this.type == EXU.TYPE.MBP1;
        public bool isMOB => this.type == EXU.TYPE.MOB;

        public DateTimeOffset ExpirationTime =>     DateTimeOffset.FromUnixTimeMilliseconds(expiration / 1_000_000);

        [MemoryPackConstructor]
        public EXU()
        {

        }

        public EXU.TYPE getFeedType() => this.type;
         

      
        public int ToIndex(int pResolution = 1)
        {
            return (int)Utils.getIndexByNanos(this.serverTS, pResolution);
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]

        public double getDelayInMS()
        {
            // 1,000,000 nanoseconds = 1 millisecond
            // Dividing by 1,000,000.0 converts to ms with decimal remainder
            double ms =this.delay / 1_000_000.0;

            // Round to 3 decimal places (the microsecond digit)
            return Math.Round(ms, 3);
        }
        /*
        public EXU clone()
        {
            return new EXU()
            {
                id = this.id,
                type = this.type,
                datetime = this.datetime,
                delay = this.delay,
                openInterest = this.openInterest,
                fundingRate = this.fundingRate,
                markPrice = this.markPrice,
                indexPrice = this.indexPrice,
                asset = this.asset, 
                side = this.side,
                instrument = this.instrument,
                
            };
        }*/

        /*
        public double getSpread()
        {
            if (this.asks == null && this.bids == null && double.IsNaN(this.askPrice) == false && double.IsNaN(this.bidPrice) == false)
                return this.askPrice - this.bidPrice;

            if (this.asks != null && this.asks.Count() > 0 && this.bids != null && this.bids.Count() > 0)
                return this.asks.Min(x => x.price) - this.bids.Max(x => x.price);

            return double.NaN;
        }*/
       
        public override string ToString()
        {
            var symbol = Cramos.get().getAsset(this.asset)!=null ? Cramos.get().getAsset(this.asset).fqsymbol : "UNKNOWN";

            var message = "EXU [" + this.type + "] for ["+symbol+"] # ["+instrument+"] with ts (" + this.serverTS.nanos() + ") with arrival (" + this.clientTS.nanos() + ") having delay ("+(this.delay/1000_000d)+") ms id ("+this.id+")";                       

            if (this.type == TYPE.MOB) 
                message += "Flag ("+ this.FlagsToString()+") with price ("+this.price.R()+") size ("+this.size+") and action ("+this.action.ToString()+")";
            
            if (this.type == TYPE.MBP1)            
                message += "Flag ("+ this.FlagsToString()+") askPrice (" + this.askPrice.R() + ") askSize (" + this.askSize + ") askCount (" + this.askCount + ") bidPrice (" + bidPrice.R() + ") bidSize (" + bidSize + ") bidCount (" + bidCount + ")";            

            if (this.type == TYPE.STATISTICS)
                message += "OpenInterest (" + this.openInterest.R() + ")";

            if (this.type == TYPE.STATUS)            
                message += "Status (" + this.status.ToString() + ")";
            
            if (this.type == TYPE.DEFINITIONS)           
                message += "Definitions limitUp (" + this.limitUp + ") limitDown ("+this.limitDown+") minlotsize ("+this.minLotSize+") multiplier ("+this.multiplier+") with expiration ("+this.ExpirationTime + ")";
            


            /*
                        if (this.type == TYPE.TRADE || this.type == TYPE.LIQUIDATION)
                        {
                            message += " Price ("+this.price.R(4)+") with Amount ("+this.size.R(4)+") with side ("+this.side+")";
                        }

                        if (this.type == TYPE.QUOTES)
                        {
                            message += " best askPrice (" + this.askPrice.R(4) + ") askAmount (" + this.askSize.R(4) + ") best bidPrice(" + this.bidPrice.R(4) + ") bidAmount (" + this.bidSize.R(4) + ")";
                        }   
                        */
            return message;
        }


    }   
}



