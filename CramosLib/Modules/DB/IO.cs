using Cramos;
using Dapper;
using FreeRedis;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Xml.Linq;

namespace Cramos
{



    public class IO
    {
        public enum MODE { REDIS, PG };
        public const string GLOBAL_CHANNEL = "GLOBAL";

        private MODE mode;
        private RedisClient client;
        private string connString;
        private List<string> subscriptions;
        private Cramos cramos;
        private DB listener;
        private DB db;
        private bool subscribed;
        private List<string> subscriptionQueue;

        public RedisClient getClient() => this.client;
        private Action<iUpdate> payloadCallback;

        public IO(Cramos pCramos, string pIP, string pDatabase, MODE pMode)
        {

            this.cramos = pCramos;
            this.subscriptions = new List<string>();
            var redisPort = pCramos?.config?.redisPort ?? 6379;
            var redisPass = pCramos?.config?.redisPass;
            this.connString = pIP + ":" + redisPort + ",defaultDatabase=" + (pDatabase ?? "0") + (!string.IsNullOrWhiteSpace(redisPass) ? ",password=" + redisPass : "");
            this.subscribed = true;
            
            this.subscriptionQueue = new List<string>();
            /*
            this.client = new RedisClient(this.connString);
            var info = client.Info();

            Log.info("IO", info);
            */
            this.mode = pMode;

            if (pMode == MODE.PG)
            {
                this.cramos.mod<DBMS>().requestPrivateDBAccessor(this);
                this.listener = this.cramos.mod<DBMS>().spawnAnonymousAccessor();
                this.db = this.cramos.mod<DBMS>().spawnAnonymousAccessor();
                this.setupPGListener();
            }

        }

        public void setPayloadCallback(Action<iUpdate> pCB)
        {
            this.payloadCallback = pCB;
        }

        private string generateChannel(string[] pQualifiers)
        {
            return this.cramos.environment + "." + String.Join(".", pQualifiers.Where(x => x != null));
        }


        public bool subscribe(params string[] pQualifiers)
        {

            var channelName = this.generateChannel(pQualifiers);

            try
            {
                Log.info("IO", "Susbcribing to (" + channelName + ")");


                if (this.mode == MODE.REDIS)
                {
                    if (channelName.Contains("*"))
                        this.client.PSubscribe(channelName, handleInput);
                    else
                        this.client.Subscribe(channelName, handleInput);
                }

                if (this.mode == MODE.PG)
                {
                    this.subscriptionQueue.Add("LISTEN " + this.normalizeChannel(channelName));
                }

                this.subscriptions.Add(channelName);

            }
            catch (Exception e)
            {
                Log.error("IO", "Error during subscriptions to (" + channelName + ") with (" + e.Message + ")");
            }

            return true;
        }
        /**
 * 
<ENV>.GLOBAL // All non asssettypes events

<ENV>.<EXCHANGE>.<ASSET>.FEEDS.<ORDERBOOK>
<ENV>.<EXCHANGE>.<ASSET>.FEEDS.<TRADES>
<ENV>.<EXCHANGE>.<ASSET>.<ORDERS>.<ACCOUNT>


*/
        public void publish(iUpdate pUpdate)
        {
            pUpdate.source = this.cramos.getRunID();

            if (pUpdate is AssetTypeUpdate)
            {

                var asset = this.cramos.getAsset(pUpdate.asset.Value);
                if (asset != null)
                {
                    string a = null;
                    string b = null;

                    /*
                    if (pUpdate is EXUTrade)
                    {
                        a = "feeds";
                        b = "trades";
                    }
                    if (pUpdate.type == SimpleEXU.TYPE.OB_SNAPSHOT || pUpdate.type == SimpleEXU.TYPE.OBCHANGE)
                    {
                        a = "feeds";
                        b = "orderbooks";
                    }*/

                    if (pUpdate is OrderUpdate)
                    {
                        a = "orders";
                        b = (pUpdate as OrderUpdate).account;
                    }


                    //pUpdate.channel = this.generateChannel(new string[] { asset.getExchange().ToString(), asset.symbol, a, b });
                    var chan = this.generateChannel(new string[] { asset.getExchange().ToString(), asset.fqsymbol, a, b });

                    if (mode == MODE.REDIS)
                        this.client.Publish(chan, encode(pUpdate));

                    if (mode == MODE.PG)
                        this.db.connection.Execute("SELECT pg_notify(@channel, @payload)", new { channel = this.normalizeChannel(chan), payload = encode(pUpdate) });
                }

                return;
            }

            // pUpdate.channel = this.generateChannel(new string[] { GLOBAL_CHANNEL });
            var channel = this.generateChannel(new string[] { GLOBAL_CHANNEL });

            if (mode == MODE.REDIS)
                this.client.Publish(channel, encode(pUpdate));

            if (mode == MODE.PG)
                this.db.connection.Execute("SELECT pg_notify(@channel, @payload)", new { channel = this.normalizeChannel(channel), payload = encode(pUpdate) });

        }


        private string unnormalizeChannel(string pChannel)
        {
            if (this.mode == MODE.PG)
                return pChannel.Replace("_", ".").ToUpper();

            return pChannel;
        }


        private string normalizeChannel(string pChannel)
        {
            if (this.mode == MODE.PG)
                return pChannel.Replace(".", "_").ToLower();

            return pChannel;
        }

        private void setupPGListener()
        {
            var listener = new Thread(async () =>
            {
                this.listener.connection.Notification += async (o, e) =>
                {
                    if (e != null && e.Payload != null)
                    {
                        this.handleInput(unnormalizeChannel(e.Channel), e.Payload);
                    };
                };

                while (subscribed)
                {
                    if (this.subscriptionQueue.Count() > 0)
                    {
                        foreach (var item in this.subscriptionQueue)
                            this.listener.execute(item);

                        this.subscriptionQueue.Clear();
                    }

                    if (subscriptions.Count() > 0)
                        this.listener.connection.Wait();
                    else
                        Task.Delay(100).GetAwaiter().GetResult();
                }
            });

            listener.Start();
        }

        private void handleInput(string pChannel, object pObject)
        {
            var update = this.decode(pObject as string);
            if (update != null)
                this.payloadCallback(update);
            
        }

        private iUpdate decode(string pPayload)
        {

            var meta = pPayload.Substring(0, pPayload.IndexOf(':'));

            var typeString = meta.Substring(0, meta.IndexOf('@'));
            var sourceString = meta.Substring(typeString.Length + 1);

            var type = Utils.getTypeFor(typeString);
            if (type == null)
                return null;

            var payload = pPayload.Substring(pPayload.IndexOf(':') + 1);

            iUpdate result = null;

            if (this.mode == MODE.REDIS)
            {
                //result = MessagePackSerializer.Deserialize(type, new ReadOnlyMemory<byte>(Convert.FromBase64String(payload))) as iUpdate;
                result = JsonConvert.DeserializeObject(payload, type) as iUpdate;
            }

            if (this.mode == MODE.PG)
            {
                result = JsonConvert.DeserializeObject(payload, type) as iUpdate;
            }

            if (result == null)
                return null;

            result.source = long.Parse(sourceString);
            result.isFromNetwork = true;

            return result;
        }

        private string encode(iUpdate pUpdate)
        {
            if (this.mode == MODE.REDIS)
            {
                //var payload = MessagePackSerializer.Serialize(pUpdate.GetType(), pUpdate);

                //return pUpdate.GetType().Name + "@"+ this.cramos.getRunID()+ ":" + Convert.ToBase64String(payload);
                return pUpdate.GetType().Name + "@" + this.cramos.getRunID() + ":" + JsonConvert.SerializeObject(pUpdate);
            }

            if (this.mode == MODE.PG)
            {
                return pUpdate.GetType().Name + "@" + this.cramos.getRunID()+ ":" + JsonConvert.SerializeObject(pUpdate);
            }

            return null;
        }

        public bool unsubscribe()
        {

            foreach (var channel in this.subscriptions)
            {
                if (this.mode == MODE.REDIS)
                    this.client.UnSubscribe(channel);

                if (this.mode == MODE.PG)
                    this.subscriptionQueue.Add("UNLISTEN " + this.normalizeChannel(channel));
            }

            this.subscriptions.Clear();

            return true;
        }

        /*
        public static string generateHistoryName(DateTimeOffset pTS)
        {
            return "History_" + pTS.UtcDateTime.ToString("yyMMddHH");
        }

        virtual public bool publish(Update pUpdate)
        {
            client.Publish(this.getChannelNameFor(pUpdate.GetType()), JsonConvert.SerializeObject(pUpdate));

            return true;
        }
        */

        /*
        public History getHistory(Asset pAsset)
        {

            var history = new History(pAsset.symbol);

            foreach (var resolution in History.resolutions)
            {
                var name = pAsset.symbol + "#" + resolution;
                var data = this.client.LRange(name, 0, Candles.getReasonableSizeForResolution(resolution));

                if (data == null)
                    return null;

                var candles = new Candles(pAsset.symbol, resolution);

                foreach (var candle in data)
                {
                    if (candle == null)
                        return null;

                    var result = JsonConvert.DeserializeObject<Candle>(candle);
                    if (result == null)
                        return null;

                    candles.inject(result);
                }
                history.candles[(long)resolution] = candles;
            }

            return history;
        }


        public Assets getAssets(DateTimeOffset? pDateTime = null)
        {
            var name = pDateTime.HasValue ? DB.generateHistoryName(Utils.roundToHour(pDateTime.Value)) : "Assets";

            Log.debug("ASSETS", "Loading history (" + name + ")");

            var data = this.client.HGetAll<string>(name);
            if (data == null)
                return null;

            var result = new Assets();

            foreach (var item in data)
            {
                var payload = JsonConvert.DeserializeObject<Asset>(item.Value);
                if (payload != null)
                    result.add(payload);
            }

            return result;
        }



        public bool publishAsset(Asset pAsset, DateTimeOffset pSnapshotTime)
        {
            pAsset.history.normalize(true);

            var name = DB.generateHistoryName(pSnapshotTime);

            Log.debug("SNAPSHOT", "Snapshotted (" + pAsset.fqsymbol + ") to (" + name + ")");
            this.client.HSet<string>(name, pAsset.symbol, JsonConvert.SerializeObject(pAsset));

            this.client.HSet<string>("Assets", pAsset.symbol, JsonConvert.SerializeObject(pAsset));

            return true;
        }*/

        /*
        virtual public bool subscribeAll(Decimal pID, Action<Update> pUpdate, bool pSynchronous = false)
        {

            var SIZE = 5;
            var startID = pID == 0 ? "0-0" : intract(pID);
            this.subscribed = true;

            if (pUpdate == null || this.fetcher != null)
                return false;

            this.fetcher = new Thread(() =>
            {
                var reachedEnd = false;

                do
                {
                    var result = this.client.XRead(SIZE, 100, "HistoryLog", startID);

                    if (result != null)
                    {
                        foreach (var item in result)
                        {
                            if (item != null && item.entries != null)
                            {
                                foreach (var entry in item.entries)
                                {
                                    if (entry.fieldValues.Count() >= 4)
                                    {
                                        startID = entry.id;

                                        var update = Update.decode((string)entry.fieldValues[1], (string)entry.fieldValues[3]);
                                        if (update != null)
                                        {
                                            update.id = extract(entry.id);
                                            pUpdate(update);
                                        }
                                    }
                                }
                                if (item.entries.Count() != SIZE && reachedEnd == false)
                                {
                                    Log.debug("REDIS", "Probably reached end of history start");
                                    reachedEnd = true;
                                }
                            }
                        }
                    }

                } while (subscribed);
            });

            this.fetcher.Start();

            if (pSynchronous)
            {
                this.fetcher.Join();
                this.fetcher = null;
            }


            return true;
        }
        */


        /*
        virtual public bool subscribeAll(Action<Update> pUpdate)
        {
            updateCallback = pUpdate;

        //    var channels = new Type[] { typeof(LiquidationUpdate), typeof(KPIUpdate), typeof(OrderUpdate), typeof(PriceUpdate), /*typeof(BidAskUpdate), typeof(CandleUpdate), typeof(AssetUpdate) 
    };

        foreach (var item in channels)

            this.client.Subscribe(this.getChannelNameFor(item), (channel,payload)=> {

                try                                       
                {
                    var result = Update.decode(item.Name, payload as string);                         
                    if (result != null)
                        pUpdate(result);

                } catch (Exception e)
                {
                    Log.warning("COM", "Exception during dequeue from redis (" + e.Message + ")");
                }
            });

        return true;
    }
    */

        /*
        public long getMaximumHistoryID()
        {
            return maximumHistoryID;
        }
        *//*
        virtual public List<Update> getHistoryLog(Decimal pKey, long pCount)
        {
            var data = client.XRange("HistoryLog", intract(pKey), "+", pCount);
            var result = new List<Update>();
            if (data == null)
                return null;

            foreach (var item in data)
            {
                var id = long.Parse(item.id.Split("-").First());
                maximumHistoryID = Math.Max(id, maximumHistoryID);
                var update = Update.decode((string)item.fieldValues[1], (string)item.fieldValues[3]);
                if (update != null)
                    result.Add(update);
            }
            //                result.Add(Candle.decode());

            return result;
        }


        virtual public Decimal? logHistory(Update pUpdate)
        {

            var result = client.XAdd<string>("HistoryLog", 84600 * 31 * 150, "*", pUpdate.encode());
            if (result == null)
                return null;

            pUpdate.id = extract(result);
            return pUpdate.id;
        }

        /*

                public History loadHistory(Asset pAsset, DateTimeOffset pTS)
                {
                    var name = generateHistoryName(pAsset.symbol, pTS);
                    var result = this.client.Get(name);

                     if (result == null)
                        return null;

                    return JsonConvert.DeserializeObject<History>(result);
                }

                virtual public bool saveHistory(string pSymbol, History pHistory, DateTimeOffset pTS, long? pHistoryKey=null)
                {
                    if (pHistoryKey.HasValue)
                        pHistory.historyStartKey = pHistoryKey;

                    this.client.Set(generateHistoryName(pSymbol, pTS), JsonConvert.SerializeObject(pHistory));

                    return true;
                }

                virtual public bool setAllCandles(string pSymbol, Candles pCandles, string pKey=null)
                {
                    var name = pKey ?? pSymbol + "#" + pCandles.resolution;

                    for (var i = 0; i < Math.Min(Candles.getReasonableSizeForResolution(pCandles.resolution), pCandles.Count()); i++)
                    {
                        var result = this.client.LPush(name, JsonConvert.SerializeObject(pCandles.get(-i)));
                    }

                    this.client.LTrim(name, 0, Candles.getReasonableSizeForResolution(pCandles.resolution));

                    return true;
                }

                virtual public bool syncCandle(string pSymbol, Candles pCandles, Candle.STATE pState)
                {                    
                    var name = pSymbol + "#" + pCandles.resolution;

                    if (pState == Candle.STATE.NEW)
                    {
                        this.client.LPush(name, JsonConvert.SerializeObject(pCandles.get(0)));
                    //    Log.debug("REDIS", "(" + pSymbol + ") saving new candle");
                    }
                    else
                    {
                      //  Log.debug("REDIS", "(" + pSymbol + ") updating candle");
                        this.client.LSet(name, 0, JsonConvert.SerializeObject(pCandles.get(0)));
                    }

                    if (new Random().Next(0,50)%50==0)
                        this.client.LTrim(name, 0, Candles.getReasonableSizeForResolution(pCandles.resolution));

                    return true;
                }

                */

        public static decimal extract(string pID)
        {
            var id = pID.Split("-");

            return decimal.Parse(id.First()) + (decimal.Parse(id.Last()) + 1) / 100000;
        }

        public static string intract(decimal? pID)
        {
            if (pID.HasValue == false)
                return "$";

            var main = Math.Floor(pID.Value);
            var sub = (pID - main) * 100000 - 1;

            return main + "-" + sub.Value.ToString("######0");
        }
    }

}

