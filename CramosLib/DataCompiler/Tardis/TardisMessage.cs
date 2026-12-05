using System;
using System.Collections.Generic;

using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Cramos
{

    public partial class TardisMessage
    {
        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("exchange")]
        public string Exchange { get; set; }

        [JsonProperty("localTimestamp")]    
        public DateTimeOffset LocalTimestamp { get; set; }

        [JsonProperty("symbol")]
        public string Symbol { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("interval")]
        public long Interval { get; set; }

        [JsonProperty("kind")]
        public string Kind { get; set; }

        [JsonProperty("open")]
        public decimal Open { get; set; }

        [JsonProperty("high")]
        public decimal High { get; set; }

        [JsonProperty("low")]
        public decimal Low { get; set; }

        [JsonProperty("close")]
        public decimal Close { get; set; }

        [JsonProperty("volume")]
        public decimal Volume { get; set; }

        [JsonProperty("buyVolume")]
        public decimal BuyVolume { get; set; }

        [JsonProperty("sellVolume")]
        public decimal SellVolume { get; set; }

        [JsonProperty("trades")]
        public decimal Trades { get; set; }

        [JsonProperty("vwap")]
        public decimal Vwap { get; set; }

        [JsonProperty("openTimestamp")]
        public DateTimeOffset OpenTimestamp { get; set; }

        [JsonProperty("closeTimestamp")]
        public DateTimeOffset CloseTimestamp { get; set; }

        [JsonProperty("timestamp")]
        public DateTimeOffset Timestamp { get; set; }

        [JsonProperty("depth")]
        public decimal Depth { get; set; }

        [JsonProperty("bids")]
        public Ask[] Bids { get; set; }

        [JsonProperty("asks")]
        public Ask[] Asks { get; set; }

        [JsonProperty("lastPrice")]
        public decimal LastPrice { get; set; }

        [JsonProperty("openInterest")]
        public long OpenInterest { get; set; }

        [JsonProperty("fundingRate")]
        public decimal FundingRate { get; set; }

        [JsonProperty("fundingTimestamp")]
        public DateTimeOffset FundingRateTimestamp { get; set; }

        [JsonProperty("predictedFundingRate")]
        public decimal PredictedFundingRate { get; set; }

        [JsonProperty("indexPrice")]
        public decimal IndexPrice { get; set; }

        [JsonProperty("markPrice")]
        public decimal MarkPrice { get; set; }

        [JsonProperty("isSnapshot")]
        public bool IsSnapshot { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("price")]
        public decimal Price { get; set; }

        [JsonProperty("amount")]
        public decimal Amount { get; set; }

        [JsonProperty("side")]
        public string Side { get; set; }
    }

    public partial class Ask
    {
        [JsonProperty("price")]
        public decimal Price { get; set; }

        [JsonProperty("amount")]
        public decimal Amount { get; set; }
    }
}
