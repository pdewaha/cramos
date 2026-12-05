using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.TardisStructures
{
    public partial class ExchangeInfo
    {
        [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
        public string Id { get; set; }

        [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
        public string Name { get; set; }

        [JsonProperty("enabled", NullValueHandling = NullValueHandling.Ignore)]
        public bool? Enabled { get; set; }

        [JsonProperty("availableSince", NullValueHandling = NullValueHandling.Ignore)]
        public DateTimeOffset? AvailableSince { get; set; }

        [JsonProperty("availableChannels", NullValueHandling = NullValueHandling.Ignore)]
        public List<string> AvailableChannels { get; set; }

        [JsonProperty("availableSymbols", NullValueHandling = NullValueHandling.Ignore)]
        public List<AvailableSymbol> AvailableSymbols { get; set; }

        [JsonProperty("datasets", NullValueHandling = NullValueHandling.Ignore)]
        public Datasets Datasets { get; set; }

        [JsonProperty("incidentReports", NullValueHandling = NullValueHandling.Ignore)]
        public List<IncidentReport> IncidentReports { get; set; }
    }

    public partial class AvailableSymbol
    {
        [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
        public string Id { get; set; }

        [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
        public string Type { get; set; }

        [JsonProperty("availableSince", NullValueHandling = NullValueHandling.Ignore)]
        public DateTimeOffset? AvailableSince { get; set; }

        [JsonProperty("availableTo", NullValueHandling = NullValueHandling.Ignore)]
        public DateTimeOffset? AvailableTo { get; set; }
    }

    public partial class Datasets
    {
        [JsonProperty("formats", NullValueHandling = NullValueHandling.Ignore)]
        public List<string> Formats { get; set; }

        [JsonProperty("exportedFrom", NullValueHandling = NullValueHandling.Ignore)]
        public DateTimeOffset? ExportedFrom { get; set; }

        [JsonProperty("exportedUntil", NullValueHandling = NullValueHandling.Ignore)]
        public DateTimeOffset? ExportedUntil { get; set; }

      /*  [JsonProperty("stats", NullValueHandling = NullValueHandling.Ignore)]
        public Stats Stats { get; set; }*/

        [JsonProperty("symbols", NullValueHandling = NullValueHandling.Ignore)]
        public List<Symbol> Symbols { get; set; }
    }

/*    public partial class Stats
    {
        [JsonProperty("trades", NullValueHandling = NullValueHandling.Ignore)]
        public long? Trades { get; set; }

        [JsonProperty("bookChanges", NullValueHandling = NullValueHandling.Ignore)]
        public long? BookChanges { get; set; }
    }
    */
    public partial class Symbol
    {
        [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
        public string Id { get; set; }

        [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
        public string Type { get; set; }

        [JsonProperty("dataTypes", NullValueHandling = NullValueHandling.Ignore)]
        public List<string> DataTypes { get; set; }

        [JsonProperty("availableSince", NullValueHandling = NullValueHandling.Ignore)]
        public DateTimeOffset? AvailableSince { get; set; }

        [JsonProperty("availableTo", NullValueHandling = NullValueHandling.Ignore)]
        public DateTimeOffset? AvailableTo { get; set; }
        /*
        [JsonProperty("stats", NullValueHandling = NullValueHandling.Ignore)]
        public Stats Stats { get; set; }*/
    }

    public partial class IncidentReport
    {
        [JsonProperty("from", NullValueHandling = NullValueHandling.Ignore)]
        public DateTimeOffset? From { get; set; }

        [JsonProperty("to", NullValueHandling = NullValueHandling.Ignore)]
        public DateTimeOffset? To { get; set; }

        [JsonProperty("status", NullValueHandling = NullValueHandling.Ignore)]
        public string Status { get; set; }

        [JsonProperty("details", NullValueHandling = NullValueHandling.Ignore)]
        public string Details { get; set; }
    }
}
