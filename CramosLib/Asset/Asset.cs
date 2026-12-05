using CryptoExchange.Net;
using Dapper.Contrib.Extensions;
using Npgsql.Replication;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using static Plotly.NET.StyleParam;

namespace Cramos
{
    [Table("Asset")]
    public class Asset : ifHashable
    {
        [Flags]
        public enum TYPE
        {
            EMPTY = 1,
            SPOT = 2,
            FUTURE = 4
        };

        public enum SOURCES
        {
            TRADES = 1,
            SOCIAL = 2
        };

        [Flags]
        public enum FLAGS
        {
    //        NONE        = 0,               
            WHITELISTED = 2, // Allowed to part of the system
            ENABLED     = 4, // 
            FUNDAMENTAL = 8,
            SANE        = 16,
            LOGGED      = 32,
            TRADING     = 64
        };

 
        private long? _hash;

        [ExplicitKey]
        public long id {
            get {
                return getHash();
            }
            set
            {

            }
        }

        public string symbol { get; set; }
        public string coin { get; set; }
        public string name { get; set; } // new
        public string exchange { get; set; } // new
        
        //public int state { get; set; } // new
        public int flags { get; set; } // new

        public DateTimeOffset? created { get; set; }
        public DateTimeOffset? updated { get; set; }

        public string strategy { get; set; }
        public int sources { get; set; }
        public string infrastructure { get; set; }
        public string slug { get; set; }


        public Instrument getInstrument(long pID) => this.instrumentMng.getInstrument(pID);

        //[WriteAttribute(false)]
        public DateTimeOffset? minimum => this._minimum?.FromNanos();
        private long? _minimum;

        //[Write]
        public DateTimeOffset? maximum => this.instrumentMng.maximum;
      
        public int type { get; set; }

        public decimal quoteprecision { get; set; }
        public decimal baseprecision { get; set; }
        public decimal priceprecision { get; set; }
        public decimal makerfee { get; set; }
        public decimal takerfee { get; set; }        
        public DateTimeOffset? snapshot { get; set; }
        public string quote { get; set; }

        public Position _position;


        public InstrumentManager instrumentMng;

        [Computed]
        [Write(false)]
        public string fqsymbol => this.getFQSymbol(false);


        private RawAsset _rawAsset;

        [Computed]
        [Write(false)]
        public RawAsset rawAsset
        {
            get
            {
                if (_rawAsset == null)
                    _rawAsset = Cramos.get().db.get<RawAsset>(this.symbol + "@" + this.getExchangeClient().getName());

                return _rawAsset;
            }       
        }

        [Computed]
        [Write(false)]
        public Position position
        {
            get
            {
                if (_position == null)
                    _position = new Position(this);

                return _position;
            }
            set
            {
                _position = value;
            }
        }
        
        [Computed]
        [Write(false)]
        public bool isEnabled => ((FLAGS)this.flags).HasFlag(FLAGS.ENABLED);
        [Computed]
        [Write(false)]
        public bool isLogged => ((FLAGS)this.flags).HasFlag(FLAGS.LOGGED);
        [Computed]
        [Write(false)]
        public bool isFundamental => ((FLAGS)this.flags).HasFlag(FLAGS.FUNDAMENTAL);
        [Computed]
        [Write(false)]
        public bool isWhitelisted => ((FLAGS)this.flags).HasFlag(FLAGS.WHITELISTED);
        [Computed]
        [Write(false)]
        public bool isSane => ((FLAGS)this.flags).HasFlag(FLAGS.SANE);
        [Computed]
        [Write(false)]
        public bool isTrading  => ((FLAGS)this.flags).HasFlag(FLAGS.TRADING);
        [Computed]
        [Write(false)]
        public Decimal price => (Decimal)this.instrumentMng.ActiveInstrument.price;
        

        public bool loadFromFile(Snapshot pSnapshot)
        {
            this.instrumentMng = pSnapshot.iMng;
            this.instrumentMng.wakeup(this);
          
            /*
            foreach (var item in pSnapshot.iMng.hashmap.Values)
            {
                Log.console(item.id + " " + item.metrics.get(MicroMetric.ID.OBDELAY).Count);
            }*/

            Log.info("ASSET", "Loaded snapshot with intruments("+String.Join(",", pSnapshot.iMng.hashmap.Keys)+")");

            return true;
        }

        public TYPE getType()
        {
            return (TYPE)this.type;
        }
        public Asset load(DateTimeOffset? pPointInTime=null)
        {
            return Cramos.get().mod<AssetLoader>().loadAsset(this.id, pPointInTime, this);
        }

        public Asset()
        {
            this.instrumentMng = new(this);
            created = Cramos.RealNow();
        }

        public Asset(string pSymbol)
        {
            this.instrumentMng = new(this);
            created = Cramos.RealNow();
            symbol = pSymbol;
            coin = pSymbol != null ? pSymbol.Split("-").FirstOrDefault() : null;
        }

        public bool matches(string pPattern) => this.fqsymbol.match(pPattern) || this.symbol.match(pPattern);
      
        public string getFQSymbol(bool pEscape=false)
        {
            var symbol = this.symbol+ "-" + this.getExchange().ToString();

            return pEscape ? symbol.Replace("/", "-").Replace("\\", "-") : symbol;
        }
         

        /*
        public DateTimeOffset? getLatestSnapshot(int pDepth=420)
        {
            var start = Utils.roundToDay(Cramos.RealNow()).AddDays(-1);

            for (var i = 0; i < pDepth; i++)
            {
                var file = Cramos.get().mod<Storage>().getSnapshotFor(this, start.AddDays(-i));
                if (file != null)
                {
                    if (
                           (file.candles != null && file.candles.Count() > 0)
                        )
                        return start;
                }

                start = start.AddDays(-1);
            }

            return null;
        }*/

        
        public bool hasSocial()
        {
            return this.slug != null;
        }

        public bool checkForCompleteness(bool pCheckSocialToo=true)
        {
             return this.instrumentMng != null && this.instrumentMng.ActiveInstrument.checkForCompleteness(pCheckSocialToo);        
        }

        public ExchangeClient.EXCHANGE getExchange()
        {
            return Utils.parseEnumAs<ExchangeClient.EXCHANGE>(this.exchange);
        }

        public ExchangeClient getExchangeClient()
        {
            return Cramos.get().mod<Exchanges>().getExchangeFor(this.getExchange());
        }

     
        public long getHash() => Utils.Fnv1a64Hash(this.symbol + "@" + exchange);
       
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool receiveData(EXU pUpdate, bool pUpdateCandles=true)
        {
            this._minimum = this.minimum.HasValue ? Math.Min(this._minimum.Value, pUpdate.serverTS) : pUpdate.serverTS;

            if (pUpdate.isTrade)
            {
                this.position._long.trackPrice(pUpdate);
                this.position._short.trackPrice(pUpdate);
            }

            if (this.instrumentMng.ingestUpdate(pUpdate, pUpdateCandles) == false)
                return false;

            return true; 
        }

        public void setFlag(FLAGS pFlags, bool pEnable)
        {
            if (pEnable)
                this.flags = this.flags | (int) pFlags;
            else
                this.flags = this.flags & ~(int)pFlags;
        }

        public bool hasFlags(FLAGS? pFlags=null)
        {
            return pFlags.HasValue==false || (this.flags & (int) pFlags.Value)>0;
        }
         
        public bool validateSize(decimal pSize)
        {

            if (pSize % this.baseprecision == 0)
                return true;

            Log.warning("ASSET", "Size check for (" + pSize.R(6) + ") failed on asset (" + this.getFQSymbol() + ") does not align with size resolution (" + this.baseprecision.R(6) + ")");

            return false;
        }

        public bool validatePrice(decimal pPrice)
        {
            if (pPrice % this.quoteprecision == 0)
                return true;

            Log.warning("ASSET", "Price check for ("+pPrice.R(6)+") failed on asset (" + this.getFQSymbol() + ") does not align with price resolution ("+this.quoteprecision.R(6)+")");

            return false;
        }
         

    }
}
