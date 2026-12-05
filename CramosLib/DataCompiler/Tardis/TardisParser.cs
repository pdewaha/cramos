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
    public class TardisParser
    {

        public TardisParser()
        {
        }



        public List<EXU> parse(TardisMessage pPayload, long pSequence)
        {
            var exchange = Cramos.get().mod<Exchanges>().getExchanges().Where(x => x.Value.getName() == pPayload.Exchange).Select(x=>x.Key).FirstOrDefault();

            if (exchange == null)
            {
                Log.error("TARDISPARSER", "Couldn't find exchange for key ("+pPayload.Exchange+")");
                return new List<EXU>();
            }

            var asset = Cramos.get().getAssets().get(pPayload.Symbol, exchange);

            if (asset == null)
            {
                Log.error("TARDISPARSER", "Couldn't find asset ("+ pPayload.Symbol+"@"+exchange + ")");
                return new List<EXU>();
            }

            switch (pPayload.Type)
            {
                case "trade":
                    return new List<EXU>() { this.parseTrade(pPayload, asset) };

                case "book_change":
                    
                    if (pPayload.Name!=null && pPayload.Name=="quote")
                        return new List<EXU>() { this.parseQuotes(pPayload, asset) };
                    else
                        return this.parseBookChange(pPayload, asset);

                case "derivative_ticker":
                    return new List<EXU>() { this.parseFundingFees(pPayload, asset)};

                case "liquidation":
                    return new List<EXU>() { this.parseLiquidations(pPayload, asset)};

                case "quote":
                    return new List<EXU>() { this.parseQuotes(pPayload, asset) };

                case "disconnect":
                    return new List<EXU>() { this.parseDisconnect(pPayload, asset)};

                default:
                    return null;
            }
        }

        private EXU parseQuotes(TardisMessage msg, Asset pAsset)
        {

            
            return new EXU()
            {
                //id = msg.Id,
                type = EXU.TYPE.MBP1,
                asset = pAsset.id,
              //  datetime = msg.Timestamp,
                delay = Utils.ToDelay(msg.Timestamp),/*
                askPrice = msg.Asks!=null && msg.Asks.Length>0 ? (double)msg.Asks.First().Price : double.NaN,
                askSize = msg.Asks != null && msg.Asks.Length > 0 ? (double)msg.Asks.First().Amount : double.NaN,
                bidPrice = msg.Bids != null && msg.Bids.Length > 0 ? (double)msg.Bids.First().Price : double.NaN,
                bidSize = msg.Bids != null && msg.Bids.Length > 0 ? (double)msg.Bids.First().Amount : double.NaN,*/
                id = 0,
            };
            return null;
        }

        private EXU parseLiquidations(TardisMessage msg, Asset pAsset)
        {

            return new EXU()
            {
                //id = msg.Id,
                //type = EXU.TYPE.LIQUIDATION,
                asset = pAsset.id,
             //   datetime = msg.Timestamp,
                delay = Utils.ToDelay(msg.Timestamp),   /*            
                price = (double)msg.Price,
                id = 0,
                size = (float)msg.Amount, // * (msg.Side == "sell" ? -1f : 1f),
                side = (msg.Side == "sell" ? EXU.SIDE.SELL : EXU.SIDE.BUY),*/
            };
        }

        private EXU parseFundingFees(TardisMessage msg, Asset pAsset)
        {

            return new EXU()
            {
                //id = msg.Id,
                //type = EXU.TYPE.FUNDINGFEE,
                asset = pAsset.id,
              //  datetime = msg.Timestamp,
                delay = Utils.ToDelay(msg.Timestamp),

                //fundingRate = (double)msg.FundingRate,
                openInterest = Math.Round((double)msg.OpenInterest,2),
   
                //markPrice= (double) msg.MarkPrice,
                //indexPrice = (double)msg.IndexPrice,
                //lastPrice= msg.LastPrice,
       
            };
        }

        
        private List<EXU> parseBookChange(TardisMessage msg, Asset pAsset)
        {
            try
            {
                //Log.console("> delay (" + Utils.ToDelay(msg.Timestamp) + ") vs localtimestamp " + msg.LocalTimestamp.ms()+" vs msg date "+msg.Timestamp.ms()+" vs Now() "+Cramos.Now().ms());
                var obcs = new OBCS()
                {
                    asks = msg.Asks.Select(x => ((double)x.Price, (double)x.Amount)).ToArray(),
                    bids = msg.Bids.Select(x => ((double)x.Price, (double)x.Amount)).ToArray()
                };

                throw new Exception("TARDIS OLD CODE, not compatible");

                //return OBTools.map(msg.Timestamp, Utils.ToDelay(msg.Timestamp), (msg.IsSnapshot ? EXU.TYPE.OB_SNAPSHOT : EXU.TYPE.OBCHANGE), 0, pAsset.id, obcs);
            } catch (Exception e) {
                Log.error("TARDISPARSER", "Couldn't parse tardis message ("+msg.Symbol+"@"+msg.Exchange+") because of ("+e.Message+") with content ("+JsonConvert.SerializeObject(msg)+")", e);
            }

            return new List<EXU>();
        }

        private EXU parseTrade(TardisMessage msg, Asset pAsset)
        {
       
            return
                    new EXU()
                    {
                        //id = msg.Id,
                        type = EXU.TYPE.TRADE,
                        asset = pAsset.id,
                    //    datetime = msg.Timestamp,
                        delay = Utils.ToDelay(msg.Timestamp),/*
                        price = (double)msg.Price,
                        id = 0,
                        size = (float)msg.Amount, // * (msg.Side == "sell" ? -1f : 1f),
                        side = (msg.Side == "sell" ? EXU.SIDE.SELL : EXU.SIDE.BUY),*/

                    };

        }

        private EXU parseDisconnect(TardisMessage msg, Asset pAsset)
        {
            return  new EXU()
                    {
                      //  datetime = msg.Timestamp,
                        //type = EXU.TYPE.DISCONNECT,
                        delay = Utils.ToDelay(msg.Timestamp),
                        asset = pAsset.id,
            };
        }
    }
}
