using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Cramos
{
    public class CryptoScreener
    {
        public const int ITEMS = 20;
        public const string MANUAL = null;
        public const string WHITELIST = "BTC,ETH,LTC,SOL,DOT,ADA,DEFI,ALT,SHIT,EXCH,MID,PRIV,DRGN";
        public const string BLACKLIST = "PERP-PERP,SHIB";
        public const double MIN_VOLUMEUSD = 999999d;
        public const decimal MIN_PRICE = 0.001m;
        public const decimal MAX_PRICE = 999999m;

        List<string> manual;
        List<string> whitelist;
        List<string> blacklist;

        Assets assets;
        public CryptoScreener(Assets pAssets)
        {
            assets = pAssets;
            whitelist = WHITELIST.Split(',').Select(x => x.Trim().ToUpper()).ToList();
            blacklist = BLACKLIST.Split(',').Select(x => x.Trim().ToUpper()).ToList();
            manual = MANUAL!=null ? MANUAL.Split(',').Select(x => x.Trim().ToUpper()).ToList() : null;  
        }
        /*

        public Assets filter()
        {

            var reduction = assets.Reduce(x => isOkWithManual(x.symbol) && (isWhitelisted(x.symbol) || (isBlacklisted(x.symbol) == false && x.price > MIN_PRICE && x.price < MAX_PRICE)));

            Log.info("SCREENER", "Reduced crypto items by ("+reduction+") elements");

            return assets;
        }*/
        
        public bool isOkWithManual(string pSymbol)
        {
            return manual==null || this.manual.Where(x => pSymbol.ToUpper().Contains(x)).Count() > 0;
        }
        
        public bool isWhitelisted(string pSymbol)
       
        {
            return false;
            //       var whitelist = (Settings.TESTING ? new List<string>(Settings.TEST_ASSETS) : this.whitelist);

           // return whitelist.Where(x => pSymbol.ToUpper().Contains(x)).Count() > 0;
            
        }

        public bool isBlacklisted(string pSymbol)
        {                     
            return this.blacklist.Where(x=>pSymbol.ToUpper().Contains(x)).Count() > 0;
        }
        /*
        public Assets Reduce(int pAmount)
        {
            
            this.filter();

            Log.info("SCREENER", "Assets chosen by screener ("+ this.assets.ToString() +")");

            this.assets.Reduce(x => isWhitelisted(x.symbol));
            this.assets.Limit(pAmount);

            return this.assets;


            foreach (var item in this.assets.Where(x => set.Select(a => a.symbol).Contains(x.symbol) == false).OrderBy(x => x.kpis.altRank).Take(pAmount - set.Count()))
                set.Add(item);

        }*/

    }
}
