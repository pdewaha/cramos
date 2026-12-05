using CommandLine;
using Dapper;
using Newtonsoft.Json;
using Npgsql;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static Cramos.Candles;

namespace Cramos
{
    public class AssetLoader : Module
    {    
        public AssetLoader(Cramos pCramos) : base(pCramos)
        {
         
            
        }
         
        async public override Task<bool> init()
        {

            
            return true;
        }
        /*
        public bool loadAssets(Assets pAssets)
        {
            return this.loadAssets(pAssets, false) != null;
        }*/

        async public Task<List<Asset>> loadAssets(Assets pAssets, bool pStreamToo, Action<EXU> pCustomCallack, bool pIgnoreCoherence=false)
        {
            Log.debug("ASSETLOADER", "Preparing (" + pAssets.getSelected().ToSymbols(true).limit(40) + ")");

            var failed = new List<Asset>();
            var loadlist = new List<Asset>();

            foreach (var asset in pAssets.getSelected())
            {
                asset.setFlag(Asset.FLAGS.ENABLED, false);
                asset.setFlag(Asset.FLAGS.TRADING, false);

                if (asset.load() != null)
                {                    
                    loadlist.Add(asset);
                } 
                else
                {                    
                    failed.Add(asset);                    
                }
            }

            if (pStreamToo)
            {
                Log.info("ASSETLOADER", "Starting streams for (" + loadlist.Count() + ") with failed (" + failed.Select(x => x.getFQSymbol()).limit(40) + ")");
                var tc = new TaskCompletionSource<bool>();
                this.cramos.mod<Relay>().startStream(pAssets.getUsingPolicy(loadlist), pCustomCallack, tc);
                Task.WaitAny(Task.Delay(4000), tc.Task);
                Log.debug("ASSETLOADER", "Continuing loading assets");
            }


            if (pIgnoreCoherence == false)
            {
                foreach (var asset in loadlist)
                {

                    if (this.synchUp(asset) != null)
                    {
                        Log.debug("ASSETLOADER", "Asset (" + asset.fqsymbol + ") has been put on ready list");
                        if (asset.checkForCompleteness(false))
                            asset.setFlag(Asset.FLAGS.ENABLED, true);
                        else
                            Log.warning("ASSETLOADER", "Asset (" + asset.fqsymbol + ") is not complete after synchup");

                    }
                    else
                        Log.warning("ASSETLOADER", "Asset (" + asset.fqsymbol + ") couldn't be synchedup");

                }

                loadlist = loadlist.Where(x => x.isEnabled).ToList();

                if (loadlist.Count() == 0)
                {
                    Log.error("ASSETLOADER", "Couldn't load any assets, stop stream if needed");
                    if (pStreamToo)
                        this.mod<Relay>().stopStream();
                }

                Log.info("RELAY", "Relay done loading (" + loadlist.Count() + ") assets");
            }
        
            return loadlist;
        }

        public Asset loadAsset(ExchangeClient.EXCHANGE pExchange, string pSymbol, DateTimeOffset? pPointInTime = null)
        {
            var result = this.db.getAsset(pExchange.ToString(), pSymbol);

            return result != null ? this.loadAsset(result.id, pPointInTime) : null;
        }


        public Asset loadAsset(long pID, DateTimeOffset? pPointInTime = null, Asset pAsset = null)
        {

            var asset = pAsset ?? this.cramos.db.get<Asset>(pID);
            if (asset == null)
                return null;

            var pointInTime = Utils.roundToDay(pPointInTime ?? this.cramos.mod<Storage>().findMostRecent(asset, typeof(Snapshot).Name));

            if (pointInTime == null)
            {
                Log.warning("ASSETLOADER", "Couldnt find date to load for (" + asset.fqsymbol + ")");
                return null;
            }

            Log.debug("ASSETS", "Loading asset (" + pID + ") with point in time (" + pointInTime + ")");

            var snapshot = this.mod<Storage>().getSnapshotFor(asset, pointInTime.Value);

            if (snapshot == null)
                return asset;

            var hasData = (snapshot != null) && snapshot.isValid();

            if (hasData == false)
                return asset;

            asset.loadFromFile(snapshot);

            Log.debug("ASSETS", "Asset (" + asset.fqsymbol + ") loaded with snapshot date ("+ pointInTime.Value.Date+ ")");

            return asset;
        }


        public Asset synchUp(Asset pAsset)
        {
            try
            {
                var edge = Utils.roundToDay(pAsset.instrumentMng.last.serverDateTime).AddDays(1);
                do
                {

                    Log.debug("ASSETLOADER", "Synching up (" + pAsset.getFQSymbol(false) + ") for day (" + edge + ")");

                    var dataset = LeecherEXUWriter.read(pAsset, edge);

                    if (dataset == null)
                    {
                        Log.warning("ASSETLOADER", "Couldn't synchup (" + pAsset.getFQSymbol(false) + ") at day (" + edge.R() + ")");
                        return null;
                    }

                    pAsset.instrumentMng.loadDataPoints(dataset);

                    edge = edge.AddDays(1);

                } while (edge <= Utils.roundToDay(Cramos.RealNow()));

                return pAsset;
             
            } catch (Exception e)
            {
                Log.error("ASSETLOADER", "Error loading asset on stream logs for (" + pAsset.getFQSymbol() + ")");
            }

            return null;
        }

        /*
        async public Task<Asset> loadAsset(long pID, DateTimeOffset? pPointInTime = null, Asset pAsset = null)
        {
            var pointInTime = Utils.roundToDay(pPointInTime ?? Cramos.RealNow());

            Log.debug("ASSETS", "Loading asset (" + pID + ") with point in time (" + pointInTime + ")");

            var asset = pAsset ?? this.cramos.db.get<Asset>(pID);
            if (asset == null)
                return null;


   
            var candles = await this.loadCandles(new List<Asset>() { asset }, pointInTime);
            if (candles == null)
                return null;

            var trades = await this.loadTrades(new List<Asset>() { asset }, pointInTime);
            if (trades == null)
                return null;

            var hasData = (trades != null && candles != null);//(asset.maximum.HasValue && asset.minimum.HasValue);

            if (hasData == false)
                return asset;

            pAsset.history = new History(pAsset);
            //pAsset.history.loadDataPoints(trades[pAsset], candles);

            Log.debug("ASSETS", "Asset (" + asset.fqsymbol + ") loaded with checkpoint (" + asset.history.trades[0].ToString() + ")");

            /*
            if (asset.history.candles[(int)Candles.RES.I_1d].Count() > 0)
                asset.price = asset.history.candles[(int)Candles.RES.I_1d].Last(0).Close;
            else
                asset.price = asset.history.trades.Count() > 0 ? asset.history.trades[0].price : 0d;
            *//*

            return asset;
        }
    */

        /*
        async public Task<bool> loadCandles(List<Asset> pAssets, DateTimeOffset pPIT)
        {
            foreach (var asset in pAssets)
            { 
                foreach (var res in Candles.getResolutions())
                {                    
                    var candleTypes = new List<string>() { "trade_bar_" + ((int)res) + "s" };

                    var depth = Math.Ceiling((History.getSizeFor(res, Cramos.get().getHistoryPolicy()) * (double)res));

                    var messages = await this.cramos.mod<Relay>().getAPI().fetch(pAssets, TardisUrlBuilder.OPTIONS.EMPTY, Utils.roundToDay(pPIT.AddSeconds(-depth)), Utils.roundToDay(pPIT), candleTypes);
                    if (messages == null)
                        throw new Exception("Couldn'f fetch tardis data for ("+ candleTypes.First() + ")");

                    foreach (var msg in messages) {

                        var candle = asset.history.candles[(int)res].allocateOrGet(msg.OpenTimestamp, true);

                        candle.Open = (double)msg.Open;
                        candle.High = (double)msg.High;
                        candle.Low = (double)msg.Low;
                        candle.Close = (double)msg.Close;
                        candle.Volume = (double) msg.Volume;
                        candle.checkpoint = msg.CloseTimestamp;
                    }                 
                }
            }

            return true;
        }

        async private Task<Dictionary<Asset, List<Trade>>> loadTrades(List<Asset> pAssets, DateTimeOffset pPIT)
        {
            var options = TardisUrlBuilder.OPTIONS.TRADE;

            var output = new Dictionary<Asset, List<Trade>>();
            var depth = History.getSizeFor(Candles.RES.TRADES, Cramos.get().getHistoryPolicy());

            foreach (var asset in pAssets)
            {
                // NEED OB merging

                var result = await this.cramos.mod<Relay>().getAPI().fetch(pAssets, options, pPIT.AddDays(1).AddMinutes(480), pPIT.AddDays(1).AddMilliseconds(-1));
                if (result == null)
                    continue;
                /*
                if (output.Count() >= depth)
                    output.Add(asset, result)
                    


                            }*//*
            }
            return null;
        }
        */
    }
}
