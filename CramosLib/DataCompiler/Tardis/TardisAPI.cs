using CsvHelper;
using CsvHelper.Configuration;
using Google.Protobuf.WellKnownTypes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.ML.Runtime;
using Newtonsoft.Json;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.Metrics;
using System.Drawing;
using System.Globalization;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using static Cramos.Candles;
using static Cramos.Pump;

namespace Cramos
{
    public class TardisAPI
    {
        public static bool USE_CURL = true;

        public class exchange
        {      
            [JsonProperty("id")]
            public string Id { get; set; }

            [JsonProperty("name")]
            public string Name { get; set; }

            [JsonProperty("enabled")]
            public bool Enabled { get; set; }

            [JsonProperty("supportsDatasets")]
            public bool SupportsDatasets { get; set; }

            [JsonProperty("availableSince")]
            public DateTimeOffset AvailableSince { get; set; }

            [JsonProperty("availableChannels")]
            public string[] AvailableChannels { get; set; }
        }

        private string apiKey;
        private string endpoint;
        private Assets assets;
        
        public TardisAPI(Assets pAssets, string pEndpoint, string pAPIKey)
        {
            this.apiKey = pAPIKey;
            this.endpoint = pEndpoint;
            this.assets = pAssets;
        }

        async public Task<TardisStructures.ExchangeInfo> getExchangeMetaData(string pExchange)
        {
            var client = new RestClient("https://api.tardis.dev");
            var request = new RestRequest("/v1/exchanges/"+pExchange, RestSharp.Method.Get);

            request.RequestFormat = DataFormat.Json;

            RestResponse payload = await client.ExecuteAsync(request);

            if (payload.IsSuccessful == false || payload.Content == null)
                return null;
      
            return JsonConvert.DeserializeObject<TardisStructures.ExchangeInfo>(payload.Content);
        }

        async public Task<List<exchange>> getExchanges(string pFilterForExchange=null)
        {
            var client = new RestClient("https://api.tardis.dev");
            var request = new RestRequest("/v1/exchanges", RestSharp.Method.Get);
             
            request.RequestFormat = DataFormat.Json;

            RestResponse payload = await client.ExecuteAsync(request);

            if (payload.IsSuccessful == false || payload.Content == null)
                return null;             

            var exchanges = JsonConvert.DeserializeObject<List<exchange>>(payload.Content);

            return exchanges.Where(x => pFilterForExchange == null || x.Name.ToLower().Trim() == pFilterForExchange.ToLower().Trim()).ToList();
        }

        /*
        async public Task<(DateTimeOffset start, DateTimeOffset stop)?> getHistoryDepth(Asset pAsset)
        {
            var result = await this.fetch(new List<Asset>() { pAsset }, TardisUrlBuilder.OPTIONS.EMPTY, Cramos.RealNow().AddYears(-5), Cramos.RealNow(), new List<string>() {"trade_bar_86400s"});

            if (result!=null)
                return null;

            return (result.First().Timestamp, result.Last().Timestamp);
        }

        async public Task<List<TardisMessage>> fetchTrades(List<Asset> pAssets, TardisUrlBuilder.OPTIONS pOptions, DateTimeOffset pStart, DateTimeOffset pStop, List<string> pAdditionnalOptions = null)
        {
            var parser = new TardisParser();

            var messages = await this.fetch(pAssets, pOptions, pStart, pStop);
            if (messages != null)
                return messages.Select(x => parser.parse(x).trade).Where(x => x != null).Select(x=>x.to).ToList();

            return null;
        }
        */

     
        async public Task<byte[]> fetchUsingRestSharp(string pHost, string pURL)
        {
            var client = new RestClient(pHost);
            var request = new RestRequest(pURL, RestSharp.Method.Get);

            //request.RequestFormat = DataFormat.Json;

            //request.AddHeader("X-Client", Cramos.get().config.sanClientName);
            request.AddHeader("Authorization", Cramos.get().config.tardisDevAPIKey);

            RestResponse payload = await client.ExecuteAsync(request);

            if (payload.IsSuccessful == false || payload.Content == null)
            {
                Log.error("TARDISAPI", "Error loading from tardisapi: " + (payload.ErrorMessage ?? "EMPTY") + "\n" + pURL);
                return null;
            }

            //{ getMetric(metric: "dev_activity"){ timeseriesData(slug: "ethereum" from: "2020-02-10T07:00:00Z" to: "2020-03-10T07:00:00Z" interval: "1w"){ datetime value } } }           

            return payload.RawBytes;
        }

        public long downloadUsingCurl(string pHost, string pURL, string pLocalPath)
        {
            var cmd = "curl";
            var fqurl = pHost +  pURL;
            var args = fqurl + " -v -H \"Authorization: " + Cramos.get().config.tardisDevAPIKey + "\" -o " + pLocalPath;

            try
            {
                var result = Utils.runCommand(cmd, args);

                if (result.success == false)
                    return 0;

                if (File.Exists(pLocalPath) ==false)
                {
                    Log.error("TARDISAPI", "CURL successful, but file ("+pLocalPath+") not found");
                    return 0;
                }

                if (Utils.isGZipped(pLocalPath) == false)
                {
                    File.Delete(pLocalPath);
                    return 0;
                }
                return Utils.GetFileSize(pLocalPath);
 
            } catch (Exception e)
            {
                Log.error("TARDISAPI", "Exception during curl get of data sets (" + e.Message + ")", e);
                if (File.Exists(pLocalPath))
                    File.Delete(pLocalPath);
            }

            return 0;
        }


        public byte[] fetchUsingCurl(string pHost, string pURL)
        {
            var fqurl = pHost + pURL;
            var destination = Cramos.get().mod<Storage>().getLocationFor("tmp", "curlImp" + fqurl.GetHashCode());

            try
            {
               
                if (this.downloadUsingCurl(pHost, pURL, destination) == 0)
                {
                    Log.error("TARDISAPI", "CURL fetch failed");
                    return null;
                }
       
                return File.ReadAllBytes(destination);

            }
            catch (Exception e)
            {
                Log.error("TARDISAPI", "Exception during curl get of data sets (" + e.Message + ")", e);
            }
            finally
            {

                if (File.Exists(destination))
                    File.Delete(destination);
            }

            return null;
        }

        async public Task<byte[]> fetchCSV(ExchangeClient pExchange, string pSymbol, DateTimeOffset pDay, string pType, bool pFallback)
        {
            var host = "https://datasets.tardis.dev";
            
            var year = pDay.Year;
            var month = pDay.Month.ToString().PadLeft(2, '0');
            var day = pDay.Day.ToString().PadLeft(2, '0');

            var url = "/v1/" + pExchange.getName() + "/"+pType+"/" + year + "/" + month + "/" + day + "/" + HttpUtility.UrlEncode(pSymbol) + ".csv.gz";

            return USE_CURL || pFallback ? this.fetchUsingCurl(host, url) : await this.fetchUsingRestSharp(host, url);
        }
        /*
        async public Task<List<TardisMessage>> fetch(List<Asset> pAssets, TardisUrlBuilder.OPTIONS pOptions, DateTimeOffset pStart, DateTimeOffset pStop, List<string> pAdditionnalOptions = null) { 
            try
            {
                var url = TardisUrlBuilder.buildGetter(pAssets, this.endpoint, pOptions, pStart, pStop, pAdditionnalOptions);

                var client = new RestClient(url.host);
                var request = new RestRequest(url.location, RestSharp.Method.Get);

                request.RequestFormat = DataFormat.Json;
                request.AddHeader("Authorization", this.apiKey);

                RestResponse payload = await client.ExecuteAsync(request);
                 
                if (payload.IsSuccessful == false || payload.Content == null)
                {
                    Log.warning("TARDISAPI", "Failed getting data for assets");
                    return null;
                }

                Log.debug("TARDISAPI", "Received payload of size (" + payload.Content.Length + ")");

                return this.parse<TardisMessage>(payload.Content); 

            } catch (Exception e)
            {
                Log.error("TARDISAPI", "Exception during tardis::fetch ("+e.Message+")");
            }

            return null;
        }


        private List<T> parse<T>(string pContent) where T: new()
        {
            var items = new List<T>();

            var jsonReader = new JsonTextReader(new StringReader(pContent))
            {
                SupportMultipleContent = true // This!!!
            };

            var jsonSerializer = new JsonSerializer();
            while (jsonReader.Read())
            {
                var item = jsonSerializer.Deserialize<T>(jsonReader);
                items.Add(item);
            }
            return items;
        }

                */

     
    }
}
