using Cramos;
using Cramos.Commands;
using Google.Protobuf.WellKnownTypes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using static Plotly.NET.StyleParam.LinearAxisId;

namespace Cramos
{
    public static class TardisUrlBuilder
    {
        [Flags]
        public enum OPTIONS {
            EMPTY = 1, 
            TRADE = 2, 
            OB = 4,
            DISCONNECTS = 8,
            DERIVATIVE_TICKER = 16,
            LIQUIDATIONS = 32,
            QUOTES=64,
        }

        public class Option
        {
            public string exchange;
            public string[] symbols;
            public string[] dataTypes;
            public bool withDisconnectMessages;
            public string from;
            public string to;
        }

        private static string getExchangeNameFor(ExchangeClient.EXCHANGE pExchange)
        {
            return Cramos.get().mod<Exchanges>().getExchangeFor(pExchange).getName();
        }

        public static string[] buildDatatypes(Asset pAsset, TardisUrlBuilder.OPTIONS pAllowedTypes, List<string> pAdditionnalOptions = null)       
        {
            var datatypes = pAdditionnalOptions != null ? pAdditionnalOptions : new List<string>();
            var assetType = pAsset.getExchangeClient().flags;

            if (assetType.HasFlag(Asset.TYPE.FUTURE))
            {
                if (pAllowedTypes.HasFlag(TardisUrlBuilder.OPTIONS.LIQUIDATIONS))
                    datatypes.Add("liquidation");

                if (pAllowedTypes.HasFlag(TardisUrlBuilder.OPTIONS.DERIVATIVE_TICKER))
                    datatypes.Add("derivative_ticker");

                if (pAllowedTypes.HasFlag(TardisUrlBuilder.OPTIONS.QUOTES))
                    datatypes.Add("quote");
            }

            if (assetType.HasFlag(Asset.TYPE.SPOT))
            {
                if (pAllowedTypes.HasFlag(TardisUrlBuilder.OPTIONS.QUOTES))
                    datatypes.Add("bookTicker");
            }

            if (pAllowedTypes.HasFlag(TardisUrlBuilder.OPTIONS.TRADE))
                datatypes.Add("trade");

            if (pAllowedTypes.HasFlag(TardisUrlBuilder.OPTIONS.OB))
                datatypes.Add("book_change");

            return datatypes.ToArray();
        }

        public static string builOptions(List<Asset> pAssets, string pEndpoint, OPTIONS pOptions, DateTimeOffset? pStart, DateTimeOffset? pStop, List<string> pAdditionnalOptions=null)
        {
            var options =  new List<Option>();
            var assets = pAssets; //pAssets.getSelected(true, true, true)
          
            foreach (var item in assets.GroupBy(x => x.getExchange()).Where(x => x.Key != null))
            {
                var datatypes = item.SelectMany(x => buildDatatypes(x, pOptions, pAdditionnalOptions)).Distinct().ToArray();
            
                options.Add(new()
                {
                    exchange = TardisUrlBuilder.getExchangeNameFor(item.Key),
                    symbols = item.Select(x=>x.symbol).ToArray(), 
                    dataTypes = datatypes.ToArray(),
                    withDisconnectMessages = pOptions.HasFlag(OPTIONS.DISCONNECTS)
                });

                if (pStart.HasValue && pStop.HasValue)
                {
                    options.Last().from = pStart.Value.ToString("yyyy-MM-dd");
                    options.Last().to = pStop.Value.ToString("yyyy-MM-dd");                    
                }
            }

            if (options.Count() == 0)
                return null;

            return "?options=" + HttpUtility.UrlEncode(JsonConvert.SerializeObject(options));
        }
          

        public static (string host, string location) buildGetter(List<Asset> pAssets, string pEndpoint, OPTIONS pOptions, DateTimeOffset? pStart, DateTimeOffset? pStop, List<string> pAdditionnalOptions = null)
        {
            var host = "http://" + pEndpoint.ToLower().Replace("http://", "").Replace("https://", "").Replace("ws://", "") + ":8000";

            var file = "/replay-normalized"+ builOptions(pAssets, pEndpoint, pOptions, pStart, pStop, pAdditionnalOptions);

            Log.console("Getter url set to: " + host+file);

            return (host, file);
        } 
    }
}
