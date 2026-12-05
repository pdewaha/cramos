using Dapper.Contrib.Extensions;
using Npgsql.Replication;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;

namespace Cramos 
{
    /*
     * 
     *   compilation boolean not null,
                                state integer not null default 0,
                                snapshot timestamptz,
                                errors text 

    */

    [Table("rawasset")]
    public class RawAsset
    {
        public enum STATE { OK=0, DISABLED = 1, ERROR = 2, STALE=3, MISSING=4, INCOMPLETE=5}

        [ExplicitKey]
        public string id => symbol + "@" + exchange;
        public string symbol { get; set; }

        public string exchange { get; set; }
        public string type { get; set; }
        public DateTimeOffset? start { get; set; }
        public DateTimeOffset? stop { get; set; }

        public DateTimeOffset? datastart { get; set; }
        public DateTimeOffset? datastop { get; set; }
        public bool historisation { get; set; }
        public bool downloads { get; set; }
        public string[] feeds { get; set; }
        public bool compilation { get; set; }   
        public STATE state { get; set; }
        public DateTimeOffset? snapshot { get; set; }       
        public string errors { get; set; }


        [Dapper.Contrib.Extensions.Computed] 
        public bool isFuture => this.type.match("perp", "perpetual", "futur", "future");

        public static RawAsset from(Asset pA)
        {
            
            return new RawAsset()
            {
                symbol = pA.symbol,
                exchange = pA.getExchangeClient().getName(),
                type = pA.type == (int)Asset.TYPE.SPOT ? "spot" : "perpetual",
                start = pA.minimum ?? new DateTimeOffset(Settings.DATASET_OLDEST_SCAN_START, 1, 1, 0,0,0,0,0, TimeSpan.Zero),
                stop = pA.maximum ?? Cramos.RealNow().Date,
            };
        }

        public string[] getValidCSVs(bool pAll=false)
        {
            var types = this.getValidFeeds(pAll);

            var map = new Dictionary<string, string>()
            {
                {"trade", "trades"},
                {"book_change", "incremental_book_L2"},
                {"derivative_ticker", "derivative_ticker"},
                {"quote", "quotes"},
                {"bookTicker", "quotes"},                               
                {"liquidation", "liquidations"}
            };

            return types.Select(x => map[x]).Distinct().ToArray();
        }

        public string[] getValidFeeds(bool pAll = false)
        {          
            var types = new List<string>() { "quote", "bookTicker", "trade", "book_change" };

            if (this.isFuture)
            {                
                types.add("liquidation");
                types.add("derivative_ticker");
            }

            return this.feeds != null && pAll==false ? this.feeds.Intersect(types).ToArray() : types.ToArray();
        }

        public override string ToString()
        {
            return this.symbol + "@" + this.exchange;
        }

        public string ToFQSymbol()
        {
            var exchange = Cramos.get().mod<Exchanges>().getExchangeKeyForTardis(this.exchange);
            if (exchange.HasValue == false)
                return null;

            return this.symbol + "-" + exchange.ToString();
        }

       
    }
}
