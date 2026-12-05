using System;
using System.Threading;
using Websocket.Client;
using Newtonsoft.Json;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Tensorflow.ApiDef.Types;
using System.Web;
using System.Net.WebSockets;
using System.Net.Sockets;
using System.Linq;
using static Cramos.ExchangeClient;
using static Plotly.NET.StyleParam.LinearAxisId;
using Google.Protobuf.WellKnownTypes;
 

namespace Cramos
{
    class TardisWebsocket : TardisRawWebsocket
    {
        
        public TardisWebsocket(string pEndpoint, string pAPIKey) : base(pEndpoint, pAPIKey)
        {
        }
 

        async public Task start(Assets pAssets, Action<EXU> pCallback, DateTimeOffset? pStart, DateTimeOffset? pStop)
        {
            var tardisParser = new TardisParser();
            long sequence = 0;

            base.start("ALL", pAssets.getSelected().Select(x=>RawAsset.from(x)).ToList(), (TardisMessage msg) =>
            {
                var symbol = msg.Symbol;
                var exchange = msg.Exchange;
                var result = tardisParser.parse(msg, sequence);

                if (result != null && result.Count>0)
                {
                 
                    foreach (var item in result)
                    {
                        if (item != null)
                        {
                            /*
                            if (Cramos.isVisualStudio())
                                Log.console(item.ToString());
                            */
                            item.id = (ulong)sequence++;
                            pCallback(item);
                        }
                    }
                }

            }, pStart, pStop);
        }/*

        private List<(string exchange, string symbol, string[] types)>  compiletoSymbols(Assets pAssets)
        {
            var result = new List<(string exchange, string symbol, string[] types)>();
            var allowedTypes = TardisUrlBuilder.OPTIONS.TRADE | TardisUrlBuilder.OPTIONS.OB | TardisUrlBuilder.OPTIONS.DERIVATIVE_TICKER | TardisUrlBuilder.OPTIONS.LIQUIDATIONS | TardisUrlBuilder.OPTIONS.QUOTES;

            foreach (var asset in pAssets.getSelected())                 
                result.Add((asset.getExchangeClient().getTardisName(), asset.symbol, TardisUrlBuilder.buildDatatypes(asset, allowedTypes)));

            return result;
        }    */
        
    }
}