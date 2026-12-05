using System;
using System.Collections.Generic;

using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;


namespace Cramos
{


 
   
    public partial class SanProjectsResponse
    {
        [JsonProperty("data", NullValueHandling = NullValueHandling.Ignore)]
        public SanProjects Data { get; set; }
    }

    public partial class SanProjects
    {
        [JsonProperty("allProjects", NullValueHandling = NullValueHandling.Ignore)]
        public List<SanProject> AllProjects { get; set; }
    }

    public partial class SanProject
    {
        [JsonProperty("infrastructure", NullValueHandling = NullValueHandling.Ignore)]
        public string Infrastructure { get; set; }

        [JsonProperty("slug", NullValueHandling = NullValueHandling.Ignore)]
        public string Slug { get; set; }

        [JsonProperty("ticker", NullValueHandling = NullValueHandling.Ignore)]
        public string Ticker { get; set; }
    }
}


/// <summary>
/// Get Metric
/// </summary>

public partial class SanGetMetricResponse
{
    [JsonProperty("data", NullValueHandling = NullValueHandling.Ignore)]
    public Dictionary<string, GetMetric>  Data { get; set; }
    public List<Error> Errors { get; set; }
}
public partial class Error
{
    [JsonProperty("message", NullValueHandling = NullValueHandling.Ignore)]
    public string Message { get; set; }
}

public partial class GetMetric
{
    [JsonProperty("timeseriesDataPerSlug", NullValueHandling = NullValueHandling.Ignore)]
    public List<GetMetricDataPoint> TimeseriesDataPerSlug { get; set; }
}

public partial class GetMetricDataPoint
{
    [JsonProperty("data", NullValueHandling = NullValueHandling.Ignore)]
    public List<GetMetricValue> Data { get; set; }

    [JsonProperty("datetime", NullValueHandling = NullValueHandling.Ignore)]
    public DateTimeOffset? Datetime { get; set; }
}

public partial class GetMetricValue
{
    [JsonProperty("slug", NullValueHandling = NullValueHandling.Ignore)]
    public string Slug { get; set; }

    [JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
    public double? Value { get; set; }
}