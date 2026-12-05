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
using Cramos.Commands;
using System.Diagnostics.CodeAnalysis;

namespace Cramos
{
    public class TardisRawWebsocket
    {
        
        private WebsocketClient client;
        private string apiKey;
        private string endpoint;
        private List<RawAsset> symbols;
        private ManualResetEvent exitEvent;
        private string label;

        public TardisRawWebsocket(string pEndpoint, string pAPIKey)
        {
            this.apiKey = pAPIKey;
            this.endpoint = pEndpoint;
            this.exitEvent = new ManualResetEvent(false);
        }

        public void start(string pLabel, List<RawAsset> pSymbols, Action<TardisMessage> pCallback, DateTimeOffset? pStart, DateTimeOffset? pStop)
        {

            this.symbols = pSymbols;
            this.label = pLabel;

            var tardisParser = new TardisParser();

            long sequence = 0;

            this.start((TardisMessage msg) =>
            {

                Counters.get().AbsorbedDps++;

                if (pCallback != null)
                    pCallback(msg);
                 
            }, pStart, pStop);
        }


        private string buildURL(DateTimeOffset? pStart, DateTimeOffset? pStop)
        {
            var filePoint = (pStart.HasValue && pStop.HasValue) ? "ws-replay-normalized" : "ws-stream-normalized";

            var result = "ws://" + endpoint.ToLower().Replace("http://", "").Replace("https://", "").Replace("ws://", "") + ":8001";

            result = result.Trim('/') + "/" + filePoint + builOptions(pStart, pStop);

            Log.console("Websocket ("+(this.label ?? "")+") url set to: " + result);

            return result;
        }

        public string builOptions(DateTimeOffset? pStart, DateTimeOffset? pStop)
        {
            var options = new List<TardisUrlBuilder.Option>();

            foreach (var item in this.symbols.GroupBy(x => x.exchange))
            {
                options.Add(new()
                {
                    exchange = item.Key,
                    symbols = item.Select(x => x.symbol).ToArray(),
                    dataTypes = item.SelectMany(x => x.getValidFeeds()).Distinct().ToArray(),
                    withDisconnectMessages = true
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

        public void start(Action<TardisMessage> pCallback, DateTimeOffset? pStart, DateTimeOffset? pStop)
        {
            try
            {
                if (this.symbols == null || this.symbols.Count() == 0)
                    throw new Exception("Need symbols to run tardisWebsocket");


                var uri = this.buildURL(pStart, pStop);

                var factory = new Func<ClientWebSocket>(() => new ClientWebSocket
                {
                    Options =
                    {
                        KeepAliveInterval = TimeSpan.FromSeconds(5)
                    }
                });

                this.client = new WebsocketClient(new Uri(uri), factory);
                 
                this.client.ReconnectionHappened.Subscribe(info =>
                {
                    if (info.Type == ReconnectionType.Initial)
                        return;

                //    this.registerDisconnect(pCallback);

                    Log.warning("TARDIS", "Reconnection on socket ("+(this.label??"")+") happened with type (" + info.Type+")");
                });

                this.client.ErrorReconnectTimeout = TimeSpan.FromSeconds(1);

                this.client.MessageReceived.Subscribe(msg =>
                {

                    if (msg.MessageType == WebSocketMessageType.Close)
                    {
                        Log.debug("TARDIS", "Close from server received on socket ("+(this.label ?? "")+")");
                        this.close();
                        // await this.client.stop(WebSocketCloseStatus.NormalClosure, "", Token);
                        return;
                    }


                    if (msg.MessageType == System.Net.WebSockets.WebSocketMessageType.Text)
                    {

                        try
                        {
                            var result = JsonConvert.DeserializeObject<TardisMessage>(msg.Text);
                            if (result != null)
                            {
                            //    result.LocalTimestamp = Cramos.RealNow();
                                pCallback(result);
                            }
                        }
                        catch (Exception e)
                        {
                            Log.file("decodeerrors", "Couldn't decode message:" + msg);
                        }
                        return;
                    }

                    Log.info("WEBSOCKET", "Received unknown message ("+msg.MessageType+") on socket ("+(this.label ??"")+")");
                });


                this.client.Start();
                exitEvent.WaitOne();
            }
            catch (Exception ex)
            {
                Log.error("TARDIS", "Error during websocket " + ex.Message, ex);
            }
        }

        private void registerDisconnect(Action<TardisMessage> pCallback)
        {
            
            foreach (var item in this.symbols)
            {
                Log.info("WEBSOCKET", "Registering disconnect on ("+item+")");

                pCallback(new TardisMessage()
                {
                    Exchange = item.exchange,
                    Symbol = item.symbol,
                    LocalTimestamp = DateTime.UtcNow,
                    Timestamp = DateTime.UtcNow,
                    Type = "disconnect"
                });
            }
        }

        public void close()
        {
            this.exitEvent.Set();

            if (this.client.IsRunning)
            {
                Log.debug("TARDIS", "Closing websocket connection on socket ("+(this.label??"")+")");
                this.client.StopOrFail(WebSocketCloseStatus.NormalClosure, "Closing..");
            }

            //  this.client.Stop(System.Net.WebSockets.WebSocketCloseStatus.NormalClosure, "Closing connection on request").GetAwaiter().GetResult();
        }
    }
}