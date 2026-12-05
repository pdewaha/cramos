using Bybit.Net.Objects.Models.Spot;
using Newtonsoft.Json;
using Npgsql.Replication.PgOutput.Messages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Keras;
using Terminal.Gui;
using static Cramos.ExchangeClient;
using static Cramos.OBTools;

namespace Cramos 
{
    public class TardisCSVParser
    {

        public TardisCSVParser()
        {
        }



        public List<TardisCSVEntry> parse(TardisMessage pPayload)
        {

            switch (pPayload.Type)
            {
                case "trade":
                    return new List<TardisCSVEntry>() { this.parseTrade(pPayload) };

                case "book_snapshot":
                case "book_change":

                    if (pPayload.Name != null && pPayload.Name == "quote")
                        return new List<TardisCSVEntry>() { this.parseQuotes(pPayload) };
                    else
                        return this.parseBookChange(pPayload);

                case "derivative_ticker":
                    return new List<TardisCSVEntry>() { this.parseFundingFees(pPayload) };

                case "liquidation":
                    return new List<TardisCSVEntry>() { this.parseLiquidations(pPayload) };

                case "quote":
                    return new List<TardisCSVEntry>() { this.parseQuotes(pPayload) };

                case "disconnect":
                    return new List<TardisCSVEntry>() { this.parseDisconnect(pPayload) };

                default:
                    return null;
            }
        }

        // done
        private TardisCSVEntry parseQuotes(TardisMessage msg)
        {

            return new TardisCSVQuotes()
            {
                exchange = msg.Exchange,
                symbol = msg.Symbol,
                timestamp = msg.Timestamp.ToUnixTimeMicroseconds(),
                local_timestamp = msg.LocalTimestamp.ToUnixTimeMicroseconds(),
                ask_price = (double)msg.Asks.First().Price,
                ask_amount = (double)msg.Asks.First().Amount,
                bid_price = (double)msg.Bids.First().Price,
                bid_amount = (double)msg.Bids.First().Amount
            };
        }

        // done
        private TardisCSVEntry parseLiquidations(TardisMessage msg)
        {

            return new TardisCSVLiquidations()
            {
                exchange = msg.Exchange,
                symbol = msg.Symbol,
                timestamp = msg.Timestamp.ToUnixTimeMicroseconds(),
                local_timestamp = msg.LocalTimestamp.ToUnixTimeMicroseconds(),
                amount = msg.Amount,
                id = msg.Id,
                price = msg.Price,
                side = msg.Side,

            };
        }


        // done
        private TardisCSVEntry parseFundingFees(TardisMessage msg)
        {

            return new TardisCSVDerivativeTicker()
            {
                exchange = msg.Exchange,
                symbol = msg.Symbol,
                timestamp = msg.Timestamp.ToUnixTimeMicroseconds(),
                local_timestamp = msg.LocalTimestamp.ToUnixTimeMicroseconds(),
                funding_rate = msg.FundingRate,
                index_price = msg.IndexPrice,
                last_price = msg.LastPrice,
                mark_price = msg.MarkPrice,
                funding_timestamp = msg.FundingRateTimestamp.ToUnixTimeMicroseconds(),
                predicted_funding_rate = msg.PredictedFundingRate,
                open_interest = msg.OpenInterest,

            };
        }

        // done
        private List<TardisCSVEntry> parseBookChange(TardisMessage msg) { 

            var result = new List<TardisCSVEntry>();
            
            if (msg.Asks!=null)
            {
                foreach (var item in msg.Asks)
                {
                    result.Add(
                    new TardisCSVOrderbook()
                    {
                        exchange = msg.Exchange,
                        symbol = msg.Symbol,
                        timestamp = msg.Timestamp.ToUnixTimeMicroseconds(),
                        local_timestamp = msg.LocalTimestamp.ToUnixTimeMicroseconds(),
                        amount = (double) item.Amount,
                        price = (double) item.Price,
                        side = "ask",
                        is_snapshot = msg.IsSnapshot
                    });
                }
            }

            if (msg.Bids != null)
            {
                foreach (var item in msg.Asks)
                {
                    result.Add(
                    new TardisCSVOrderbook()
                    {
                        exchange = msg.Exchange,
                        symbol = msg.Symbol,
                        timestamp = msg.Timestamp.ToUnixTimeMicroseconds(),
                        local_timestamp = msg.LocalTimestamp.ToUnixTimeMicroseconds(),
                        amount = (double)item.Amount,
                        price = (double)item.Price,
                        side = "bid",
                        is_snapshot = msg.IsSnapshot
                    });
                }
            }

            return result;
        }


        // done
        private TardisCSVEntry parseTrade(TardisMessage msg)
        {

            return new TardisCSVTrades()
            {
                exchange = msg.Exchange,
                symbol = msg.Symbol,
                price = (double)msg.Price,
                amount = (double)msg.Amount,
                side = msg.Side,
                id = msg.Id,
                timestamp = msg.Timestamp.ToUnixTimeMicroseconds(),
                local_timestamp = msg.LocalTimestamp.ToUnixTimeMicroseconds(),

            };                 
        }

        private TardisCSVEntry parseDisconnect(TardisMessage msg)
        {
            return new TardisCSVDisconnect() {
                timestamp = msg.Timestamp.ToUnixTimeMicroseconds(),
                local_timestamp = msg.LocalTimestamp.ToUnixTimeMicroseconds(),
                exchange = msg.Exchange,
                symbol = msg.Symbol,
            };
        }
    }
}
