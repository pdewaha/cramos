using Cramos.Commands;
using Cramos.Framework.DataCompiler;
using CryptoExchange.Net;
using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.Configuration.Attributes;
using Databento.Client.Dbn;
using Databento.Client.Models;
using MathNet.Numerics;
using Microsoft.CodeAnalysis;
using Microsoft.FSharp.Data.UnitSystems.SI.UnitNames;
using System;
using System.Collections;
using System.Drawing;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Schema;
using Tensorflow.Keras;
using Tensorflow.Keras.Optimizers;
using Terminal.Gui;
using static Cramos.OBTools;
using static Slapper.AutoMapper;

namespace Cramos
{
    public class Pump
    {

        private Compiler compiler;
        private Cramos cramos;
        private Asset asset;
        private List<EXU> queue;
        private long collisions;
        private long sequenceBase;
        private ExchangeClient exchange;
        //public static List<TardisCSVOrderbook> rawOB;
        //public static List<EXU> cookedOB;
        //public static List<OBCS> obcs = new List<OBCS>();

        public Pump(Cramos pCramos, Asset pAsset, Compiler pCompiler)
        {
            this.cramos = pCramos;
            this.asset = pAsset;
            this.compiler = pCompiler;
            this.queue = new List<EXU>(8192);
            this.exchange = this.compiler.getCramos().mod<Exchanges>().getExchangeFor(this.asset.getExchange());
        }

        async public Task<List<EXU>> execute(DateTimeOffset pDay, long pSequenceBase)
        {
//            pDay = new DateTimeOffset(2025, 01, 06, 0, 0, 0, TimeSpan.Zero);

            if (Cramos.isVisualStudio())
                Cramos.get().setMute(false);

            this.sequenceBase = pSequenceBase;

            var data = new SmartQueue();


            var orderbookDataFound = false;
  
            using (crono.start("PumpOrderbooks"))
            {
                if (this.asset.getExchangeClient().feeds.HasFlag(EXU.TYPE.MOB))
                {
                    Log.debug("PUMP", "Fetching orderbook stream for (" + this.asset.fqsymbol + ") on date (" + pDay.R() + ")");

                    var tmp = this.unwrap(pDay, "mbo");

                    if (tmp == null)
                    {
                        Log.warning("PUMP", "No MBO data found for asset (" + this.asset.getFQSymbol() + "), continuing anyway");
                    }
                    else
                    {
                        await data.Add<MboMessage>(tmp);
                        orderbookDataFound = true;
                    }
                }
            }
 
            using (crono.start("PumpQuotes"))
            {
                if (this.asset.getExchangeClient().feeds.HasFlag(EXU.TYPE.MBP1))
                {
                    Log.debug("PUMP", "Fetching quotes for (" + this.asset.fqsymbol + ") on date (" + pDay.R() + ")");

                    var tmp = this.unwrap(pDay, "mbp-1");
                    if (tmp == null)
                    {
                        Log.warning("PUMP", "No Quote data found for asset (" + this.asset.getFQSymbol() + "), continuing anyway");
                    }
                    else
                    {
                        await data.Add<Mbp1Message>(tmp);
                        orderbookDataFound = true;
                    }
                }
            }

            if (orderbookDataFound == false) {
                Log.error("PUMP", "Didn't find any orderbook data at all");
                return null;
            }

            using (crono.start("PumpDefinitions"))
            {
                if (this.asset.getExchangeClient().feeds.HasFlag(EXU.TYPE.MBP1))
                {
                    Log.debug("PUMP", "Fetching definitions for (" + this.asset.fqsymbol + ") on date (" + pDay.R() + ")");

                    var tmp = this.unwrap(pDay, "definition");
                    if (tmp == null)
                    {
                        Log.debug("PUMP", "No definitions found for asset (" + this.asset.getFQSymbol() + "), continuing anyway");
                    }
                    else
                    {
                        await data.Add<Mbp1Message>(tmp);     
                    }
                }
            }


            /*
            
            using (crono.start("PumpTrades"))
            {
                if (this.asset.getExchangeClient().feeds.HasFlag(Feed.TYPE.TRADE))
                {
                    Log.debug("PUMP", "Fetching trades for (" + this.asset.fqsymbol + ") on date (" + pDay.R() + ")");

                    var tmp = this.unwrap(pDay, "trades");
                    if (tmp == null)
                    {
                        Log.error("PUMP", "Trades null");
                        return null;
                    }

                //    Log.debug("Pump", "Unwrapped Trades with (" + tmp.Count() + ") items");

                   await  data.Add<TardisCSVTrades>(tmp);
                }
            }
            */

            using (crono.start("PumpStatistics"))
            {
                if (this.asset.getExchangeClient().feeds.HasFlag(EXU.TYPE.STATISTICS))
                {
                    Log.debug("PUMP", "Fetching statistics for (" + this.asset.fqsymbol + ") on date (" + pDay.R(false) + ")"); ;

                    var tmp = this.unwrap(pDay, "statistics");

                    if (tmp == null)
                    {
                        Log.error("PUMP", "statistics null");
                        return null;
                    }

          //          Log.debug("Pump", "Unwrapped Liquidations with (" + tmp.Count() + ") items");

                    await data.Add<StatMessage>(tmp);
                }
            }

            using (crono.start("PumpStatus"))
            {
                if (this.asset.getExchangeClient().feeds.HasFlag(EXU.TYPE.STATUS))
                {
                    var tmp = this.unwrap(pDay, "status");

                    if (tmp != null)
                    {
                        //      Log.debug("Pump", "Unwrapped FundingFees with (" + tmp.Count() + ") items");
                        await data.Add<StatusMessage>(tmp);
                    }
                }
            }
             

            Log.info("PUMP", "Prepared data sources for (" + this.asset.fqsymbol + ") for (" + pDay.R(false) + ")");

            using (crono.start("PumpAbsorption"))
            {
                if (this.absorb(data, pDay) == false)
                {
                    Log.error("PUMP", "Absorption failed");
                    return null;
                }
            }            

            return this.queue;
 
        }
        
        private List<TardisCSVEntry> filterFundings(List<TardisCSVDerivativeTicker> pSet)
        {
            var result = new List<TardisCSVEntry>();
            TardisCSVDerivativeTicker last = null;

            foreach (var item in pSet)
            {
                if (last == null || /*last.funding_rate != item.funding_rate || last.funding_timestamp != item.funding_timestamp || */ last.getTimestamp().Second != item.getTimestamp().Second)
                {
                    result.Add(item);
                    last = item;
                }
            }

            return result;
        }

        private DbnFileReader unwrap(DateTimeOffset pDay, string pChannel)
        {    
            return Repo.unwrap(exchange.getName(), this.asset.symbol, pDay, pChannel);
        }


        private bool absorb(SmartQueue pData, DateTimeOffset pDay)
        {
            var edge = Utils.roundToDay(pDay);
          
            Log.debug("PUMP", "Ingestion began");

            foreach (var item in pData.records)
            {
                var exu = DBNTranslator.from(this.asset, item);
                if (exu!= null) 
                    this.queue.Add(exu);
            }
            this.queue = this.queue.OrderBy(x => x.clientDateTime).ThenBy(x=>x.id).ToList();

            var seq = (ulong)this.sequenceBase;
            for (int i = 0; i < this.queue.Count; i++)
            {
                this.queue[i].id = seq++;
            }
            
            Log.info("PUMP", "Translated input data for (" + this.asset.fqsymbol + ") for (" + pDay.R(false) + ") with total exus (" + this.queue.Count + ")");

            PumpAlyzer.inspect(this.queue);

            var error = this.queue.findError();
            if (error == null)
                return true;

            Log.error("PUMP", error);

            return false;
        }
         
    }
}
