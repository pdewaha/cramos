using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class SymbolCache
    {
        private List<Asset> assets;
        public Dictionary<long, Asset> idCache;
        public Dictionary<string, List<Asset>> symbolCache;
        public Dictionary<string, Asset> fqsymbolCache;
        public Dictionary<(string, ExchangeClient.EXCHANGE), Asset> exchangeSymbolCache;

        public SymbolCache()
        {
            this.syncTo(new List<Asset>() { });
        }

        public SymbolCache(List<Asset> pAssets)
        {
            this.syncTo(pAssets);
        }

        private void syncTo(List<Asset> pAssets)
        {
            this.assets = pAssets;
            this.idCache = pAssets.ToDictionary(x => x.id, x => x);
            this.symbolCache = pAssets.GroupBy(x => x.symbol).ToDictionary(x => x.Key, x => x.ToList());
            this.fqsymbolCache = pAssets.GroupBy(x => x.fqsymbol).ToDictionary(x => x.Key, x => x.First());
            this.exchangeSymbolCache = pAssets.ToDictionary(x => (x.symbol, x.getExchange()), x => x as Asset);
        }

        public void add(Asset pAsset)
        {
            this.idCache[pAsset.id] = pAsset;
            

            if (this.symbolCache.ContainsKey(pAsset.symbol) ==false)
                this.symbolCache[pAsset.symbol] = new List<Asset>() { pAsset };

            this.symbolCache[pAsset.symbol] = this.symbolCache[pAsset.symbol].Where(x => x.id != pAsset.id).ToList();
            this.symbolCache[pAsset.symbol].Add(pAsset);
               
            this.fqsymbolCache[pAsset.fqsymbol] = pAsset;
            this.exchangeSymbolCache[(pAsset.symbol, pAsset.getExchange())] = pAsset;
        }

        public Asset get(long pID)
        {
            return this.idCache.ContainsKey(pID) ? this.idCache[pID] : null;
        }
        public Asset get(string pSymbol, ExchangeClient.EXCHANGE? pE)
        {
            var symbol = pSymbol.ToUpper();

            if (this.fqsymbolCache.ContainsKey(symbol))
                return this.fqsymbolCache[symbol];


            if (pE.HasValue)
            {
                var tmp = (symbol, pE.Value);
                return this.exchangeSymbolCache.ContainsKey(tmp) ? this.exchangeSymbolCache[tmp] : null;
            }

       
            if (this.symbolCache.ContainsKey(symbol))
            {
                var asses = this.symbolCache[symbol];

                if (asses.Count() > 1)
                    throw new Exception("Multiple candidates for symbol (" + pSymbol + ")");

                if (asses.Count() == 1)
                    return this.symbolCache[symbol].First();
            }

            return null;
        }
    }
}
