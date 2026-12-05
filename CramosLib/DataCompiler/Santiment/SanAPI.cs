using Newtonsoft.Json;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class SanAPI
    {        
        private RestClient client;
          private Dictionary<string, int> quotas;

        async private Task<T> get<T>(Object pRequest) where T : class
        {
            var client = new RestClient("https://api.santiment.net");

            var request = new RestRequest("/graphql", Method.Post);
            request.RequestFormat = DataFormat.None; 

            request.AddHeader("X-Client", Cramos.get().config.sanClientName);
            request.AddHeader("Content-Type", "application/graphql");
            request.AddHeader("Authorization", "Apikey " + Cramos.get().config.sanApiKey);

            //if (pRequest is string)
                request.AddBody(pRequest);
            /*else
                request.AddJsonBody(pRequest);*/

            RestResponse payload =null;
            var tries = 100;
            do
            {
                payload = await client.ExecuteAsync(request);
                this.quotas = payload.Headers.Where(x => x.Name.StartsWith("x-")).ToDictionary(x => x.Name, x => Int32.Parse((string)x.Value));

                var rMin = quotas["x-ratelimit-remaining-minute"];
                var rHour = quotas["x-ratelimit-remaining-hour"];
                var rMonth = quotas["x-ratelimit-remaining-month"];

                Counters.get().SanRemainMin = rMin;
                Counters.get().SanRemainHour = rHour;
                Counters.get().SanRemainMonth = rMonth;

                Log.debug("SANAPI", "Remaining requests (" + rMin+ ") min (" + rHour + ") hour (" + rMonth + ") month");

                if (this.quotas.ContainsKey("x-ratelimit-reset") && this.quotas["x-ratelimit-reset"] > 0)
                {
                    Log.debug("SANAPI", "Throttling requests, as we are blocked by limit, continuing in (" + this.quotas["x-ratelimit-reset"] + "s)");
                    await Task.Delay(this.quotas["x-ratelimit-reset"] * 1000);
                }

            } while ((payload.IsSuccessful == false || payload.Content == null) && tries-- > 0);

            if (tries == 0)
            {
                Log.error("SANAPI", "Tried a lot to get information from SanAPI, giving up");
            }
          
            if (payload.IsSuccessful == false || payload.Content == null)
                return null;            
       
            //{ getMetric(metric: "dev_activity"){ timeseriesData(slug: "ethereum" from: "2020-02-10T07:00:00Z" to: "2020-03-10T07:00:00Z" interval: "1w"){ datetime value } } }           

            return JsonConvert.DeserializeObject<T>(payload.Content);
        }

   

        async public Task<List<SanAsset>> get(Asset pAsset, DateTimeOffset pStart, DateTimeOffset pStop)
        {
            var start = Utils.roundToHour(pStart);
            var output = new List<SanAsset>();

            while (start < pStop) {

                var ending = Utils.roundToDay(start.AddDays(1)).AddMilliseconds(-1);
                var result = await fetchMetrics(pAsset, start, ending);

                if (result==null)
                {
                    Log.warning("SanAPI", "Error during fetch of (" + pAsset.fqsymbol + ") assets from (" + start + ") start with ending ("+ending+")");
                    return null;
                }

                output.AddRange(result);

                await Task.Delay(500);
                start = ending.AddMilliseconds(1);
            }

            return output;
        }
        private static string buildRq<T>(string pSlug, T pMetric, DateTimeOffset pStart, DateTimeOffset pStop, bool pIsDaily) where T : struct, Enum
        {
            var rq = @"   
                        <METRIC>: getMetric(metric: ""<METRIC>"") {
                        timeseriesDataPerSlug(
                            from: ""<START>"" 
                            to: ""<STOP>""
                            interval: ""<DAILY>""
                            includeIncompleteData: true
                            selector: { slugs:[""<SLUGS>""]})
                            {
                                    data {
                                        slug
                                        value
                                    }
                                    datetime
                            }
                            }";

            rq = rq.Replace("<METRIC>", pMetric.ToString());
            rq = rq.Replace("<START>", pIsDaily? Utils.roundToDay(pStart).ToString("o"): pStart.ToString("o"));
            rq = rq.Replace("<STOP>", pStop > Cramos.RealNow() ? "utc_now" : pStop.ToString("o"));
            rq = rq.Replace("<SLUGS>", pSlug);
            rq = rq.Replace("<DAILY>", pIsDaily ? "1d" : "1h" );
            
            return rq;
        }

        async private Task<List<SanAsset>> fetchMetrics(Asset pAsset, DateTimeOffset pStart, DateTimeOffset pStop)
        {            
            var rq = @"{ <PAYLOAD> }";
            var rqs = new List<string>();
            var dailyIndicators = Features.getAsList<Features.DailyCapture>().Select(x => x.ToString());

            if (pAsset.slug == null) {
                Log.warning("SANAPI", "Asset (" + pAsset.fqsymbol + ") not supported by snapi");
                return null;
            }

            var metricsList = new Dictionary<string, int>();

            foreach (var metric in Features.getAsList<Features.HourlyCapture>())
            {
                var isDaily = dailyIndicators.Contains(metric.ToString());
                rqs.Add(buildRq(pAsset.slug, metric, pStart, pStop, isDaily));
                metricsList.Add(metric.ToString(), (int)metric);
            }

            foreach (var metric in Features.getAsList<Features.DailyCapture>())
            {
                var isDaily = dailyIndicators.Contains(metric.ToString());
                rqs.Add(buildRq(pAsset.slug, metric, pStart, pStop, isDaily));
                metricsList.Add(metric.ToString(), (int)metric);
            }
            rq = rq.Replace("<PAYLOAD>", String.Join(' ', rqs));
            

            var result = await this.get<SanGetMetricResponse>(rq);

            if (result != null && result.Errors != null && result.Errors.Count() > 0)
            {
                Log.error("SANAPI", "Received error (" + result.Errors[0].Message ?? "NO MESSAGE" + ")");
                return null;
            }

            if (result == null || result.Data==null)
            {
                Log.error("SANAPI", "Sanapi failed without explanation");
                return null;
            }

            if (result == null || result.Data == null)
            {
                Log.error("SANAPI", "No valid data received from san (" + result.Errors[0].Message ?? "NO MESSAGE" + ")");
                return null;
            }

            if (result.Data.Count() == 0)
            {
                Log.debug("SanAPI", "Received empty list for asset ("+pAsset.fqsymbol + ")");
                return new List<SanAsset>();
            }
            
            var heap = new Dictionary<DateTimeOffset, SanAsset>();
            try
            {

                foreach (var item in result.Data)
                {
                    var isHourly = dailyIndicators.Contains(item.Key) == false;

                    foreach (var entry in item.Value.TimeseriesDataPerSlug)
                    {
                        var ts = entry.Datetime.Value;

                        if (heap.ContainsKey(ts) == false)
                            heap.Add(ts, new SanAsset() { asset = pAsset.id, date = ts });

                        double[] workSet = null;

                        if (isHourly)
                        {
                            if (heap[ts].hourly == null)
                                heap[ts].hourly = new double[Features.getIndicatorSize()];

                            heap[ts].hourly[metricsList[item.Key]] = entry.Data.First().Value.Value;
                        }
                        else
                        {
                            if (heap[ts].daily == null)
                                heap[ts].daily = new double[Features.getIndicatorSize()];

                            heap[ts].daily[metricsList[item.Key]] = entry.Data.First().Value.Value;
                        }
                    }
                }
            } catch (Exception e)
            {
                Log.error("SanAPI", "Error during interpration of results (" + e.Message + ")", e);
            }
            if (heap.Count > 0)
            {
                var maxdate = heap.Max(x => x.Key);
                var mindate = heap.Min(x => x.Key);

                Log.debug("SanAPI", "Received for asset (" + pAsset.fqsymbol + ") (" + heap.Count() + ") elements with mindate (" + mindate + ") maxdate (" + maxdate + ")");
            } else
                Log.debug("SanAPI", "Received nothing for asset (" + pAsset.fqsymbol + ") with specified start ("+pStart+") and stop ("+pStop+")");

            return heap.Values.ToList();
        }


        async public Task<bool> syncSlugs(Assets pAssets)
        {
            var result = await this.get<SanProjectsResponse>(@"{
                                                                allProjects {
                                                                slug
                                                                ticker
                                                                infrastructure}}");

            if (result == null || result.Data == null || result.Data.AllProjects == null || result.Data.AllProjects.Count()==0)
                return false;


            var sanList = result.Data.AllProjects;

            foreach (var asset in pAssets.getAll(Asset.FLAGS.WHITELISTED))
            {
                var coin = sanList.Where(x => x.Ticker.ToLower().Equals(asset.coin.ToLower())).FirstOrDefault();

                asset.slug = coin == null ? null : coin.Slug;
                asset.infrastructure = coin == null ? null : coin.Infrastructure;
            }

            return true;
        }


    }
}
