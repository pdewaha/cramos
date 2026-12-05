using Dapper.Contrib.Extensions;
using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Contrib.Train;

namespace Cramos
{
    public class DataSetManager
    {

        //public static string[] assets = new string[] { "matic", "ftm", "dot", "eth", "btc", "dodo", "glmr", "sol", "eos", "link", "gala", "sand", "xrp" };
        // public static string[] exchanges = new string[] { "bybit-spot", "bybit", "deribit", "bitmex",/* "binance-futures", "binance",*/ }; //"kraken", "kucoin", "bitfinex", "bitfinex-derivatives", "okex-futures", "okex", "gate-io-futures", "gate-io" };

        public static string[] disabled = new string[] { "ZENUSDT", "BTTUSDT", "MINAUSDT" };

        public static DateTimeOffset START_DATE = new DateTimeOffset(2021, 12, 1, 0, 0, 0, TimeSpan.Zero);

        TardisAPI api;

        public DataSetManager()
        {
            this.api = new TardisAPI(null, Cramos.get().config.tardisEndpoint, Cramos.get().config.tardisDevAPIKey);
        }



        public List<RawAsset> getPairs()
        {
            return Cramos.get().db.connection.GetAll<RawAsset>().ToList();
        }

        async public Task<List<RawAsset>> syncRawAssets(string[] pSymbols, string[] pExchanges)
        {
             
            var symbols = pSymbols.ToArray();
            var exchanges = pExchanges.ToArray();
            var exs = await this.api.getExchanges();
            var result = new List<RawAsset>();
                       
            foreach (var exch in exs)
            {
                if (exch.Id.match(exchanges) == false)
                    continue;
                /*
                if (exch.SupportsDatasets == false)
                {
                    Log.debug("LEECHER", "Exchange (" + exch.Name + ") doesn't support datasets");
                    continue;
                }
                */
                if (pExchanges.Contains(exch.Id) == false)
                    continue;

                var exInfo = await this.api.getExchangeMetaData(exch.Id);

                if (exInfo == null)
                {
                    Log.file("dscacher", "Couldn't load exchange meta data for (" + exch.Id + ")");
                    throw new Exception("Couldn't load exchange meta data for (" + exch.Id + ")");
                }

                foreach (var symbol in symbols)
                {
                    var candidate = exInfo.Datasets == null ? null : exInfo.Datasets.Symbols.Where(x => matchId(x.Id, symbol, Settings.STABLE_COIN)).FirstOrDefault();
                     
                    if (candidate == null || candidate.AvailableSince.HasValue == false)
                    {
                        Log.debug("LEECHER", "Asset (" + symbol + ") not found on exchange (" + exch.Id + ")");
                        continue;
                    }

                    if (candidate.AvailableTo < Cramos.RealNow().ToDay())
                    {
                        Log.debug("LEECHER", "Asset (" + symbol + ") not supported anymore on exchange (" + exch.Id + ")");
                        continue;
                    }

                    var blacked = disabled.Contains(candidate.Id.ToUpper());
                    var downloads = exch.Id != "bybit-spot";

                    var ra = new RawAsset()
                    {
                        type = candidate.Type.ToLower(),
                        exchange = exInfo.Id,
                        symbol = candidate.Id.ToUpper(),
                        start = candidate.AvailableSince.Value,
                        stop = candidate.AvailableTo.Value,
                        historisation = false,
                        downloads = blacked==false && downloads,
                        compilation = blacked==false
                    };

                    var tmp = Cramos.get().db.get<RawAsset>(ra.id);

                    if (tmp == null)
                    {
                        result.Add(ra);
                        Cramos.get().db.upsert(ra);
                    }
                    else
                        result.Add(tmp);

                    
                }
            }

            return result;
        }

        private bool matchId(string pID, string pCoin, string pStableCoin)
        {
            return pID.ToLower().StartsWith(pCoin.ToLower()) && pID.ToLower().EndsWith(pStableCoin.ToLower());
        }

    }
}
