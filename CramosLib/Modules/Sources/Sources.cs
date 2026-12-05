using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class Sources : Module
    {
        private SemaphoreSlim semaphore;

        public Sources(Cramos pCramos) : base(pCramos)
        {
   
            this.semaphore = new SemaphoreSlim(1);
        }
    
        async public override Task close()
        {
    //        await this.ftx.close();
        }

        
        async public override Task<bool> init()
        {
         /*   if (await this.ftx.init() == false)
                return false;*/

            return true;
        }

        async public Task<bool> synchronizeAssets(Assets pAssets)
        {
            try
            {
                Log.info("SOURCES", "Synching assets...");

                var exchanges = this.mod<Exchanges>().getExchanges().Values;

                foreach (var exchange in exchanges)
                {
                    Log.info("SOURCES", "Synchronizing assets on exchange ("+exchange.ToString()+")");

                    var assetData = await exchange.fetchAssets(pAssets);

                      if (assetData == null)
                        return false;

                    if (assetData.Select(x=>x.id).Distinct().Count() != assetData.Select(x => x.fqsymbol).Distinct().Count())
                    {
                        Log.error("SOURCES", "Hash not unique on exchange (" + exchange.getName() + ")");
                        return false;
                    }


                    var sanApi = new SanAPI();

                    foreach (var item in assetData)
                    {
                        Log.info("SOURCES", "Synching (" + item.fqsymbol + ")");

                        var asset = this.db.getAsset(item.exchange, item.coin, item.quote);
                         
                        if (asset != null && pAssets.get(asset.id) != null)
                        {
                            asset = pAssets.get(asset.id);
                            //asset.minimum = Fixes.getMinímum(asset, item.minimum);
                            //asset.maximum = item.maximum;
                            asset.type = item.type;
                            asset.updated = Cramos.RealNow();
                            asset.quoteprecision = item.quoteprecision;
                            asset.baseprecision = item.baseprecision;
                            asset.priceprecision = item.priceprecision;
                            /*
                            if (asset.isQualifiedType() == false)
                                asset.blacklisted = true;*/
                        }

                        if (asset == null)
                        {
                            //item.blacklisted = true;
                            asset = item;
                        }
                         
                        pAssets.add(asset);
                    }

                    if (Cramos.get().config.sanEnabled)
                        await sanApi.syncSlugs(pAssets);

                }


                foreach (var asset in pAssets.getAll())
                     this.db.save(asset);

            }
            catch (Exception e)
            {
                Log.error("SOURCSE", "Failed synchronizing (" + e.Message + ")", e);
            }
            return true;
        }
    

        /*
        public Assets prepareForRelay(Assets pAssets, Action<Asset> pAllocatedCB = null, Action<Asset> pDeAllocatedCB = null)
        {
            Log.info("SOURCES", "Preparing assets for relay");

            var assets = pAssets.getList(true, false);

            this.assert(assets.Count()>0, "No assets found");

            foreach (var asset in assets)
            {
                var keyDate = Utils.roundToDay(Cramos.RealNow()).AddDays(-1);

                this.assert(asset.getLastSync<CandleSource>(1) >= keyDate, "Asset (" + asset.fqsymbol + ") has no compiled data for ("+keyDate+")");

                if (asset.isStopped()) { 
                    Log.warning("SOURCES", "Warning, asset (" + asset.fqsymbol + ") is stopped, ignoring for now..");
                    continue;
                }

                if (pAllocatedCB != null)
                    pAllocatedCB(asset);

                asset.setState(Asset.STATE.ENABLED);

                this.db.save(asset);
            }

            var enabled = pAssets.getEnabledAssetsCount();

            this.assert(enabled > 0, "All cryptos disabled, can't do anything");

            /*            this.assert(assets.Where(x => x.lastsync.HasValue == false).Count() == 0, "All relevant assets have never been synched");
                        this.assert(Utils.roundToHour(assets.Min(x => x.lastsync)) >= Cramos.RealNow().AddHours(-24), "Asset synching needed");
                        this.assert(Utils.roundToHour(assets.Min(x => x.lastboiled)) >= Cramos.RealNow().AddHours(-24), "Asset boiling needed");

                        if (Settings.USE_SANAPI)
                            this.assert(Utils.roundToHour(assets.Where(x=>x.hasSocial()).Min(x => x.lastsocialsync)) >= Cramos.RealNow().AddHours(-24), "Asset social synching needed");
            

            foreach (var asset in pAssets.getList(true, false))
            {                    
                if (pAllocatedCB != null)
                    pAllocatedCB(asset);

                asset.setState(Asset.STATE.ENABLED);

/*                if (await this.syncAsset(asset, Utils.roundToHour(asset.getLastSync<TradeSource>()), Settings.USE_SANAPI && asset.hasSocial()))
                {
                    asset.setState(Asset.STATE.ENABLED);

                    Log.info("SOURCES", "Initial prepare for ("+asset.symbol+") concluded in synchronicity (" + asset.getSynchronicity().Value + ")");                     
                }
*//*

  //              this.db.save(asset);

                if (asset.isEnabled() == false && pDeAllocatedCB==null)
                    pDeAllocatedCB(asset);
            }

            this.assert(pAssets.getEnabledAssetsCount() > 0, "All cryptos disabled, can't do anything");

            Log.info("SOURCES", "Prepared with (" + pAssets.getEnabledAssetsCount() + ") enabled");

            return pAssets;*/
        /*
            return pAssets;
        }*/

        async public Task<bool> syncAsset(Asset pAsset, bool pUseSocial)
        {
            var syncSuccess = await this.syncTrades(pAsset, Cramos.RealNow());
            var socialSuccess = syncSuccess; /*&& (pUseSocial == false || await this.syncSocialData(pAsset, pSyncPoint));*/

            if (syncSuccess==false || socialSuccess == false)
            {
                Log.error("SOURCES", "Couldn't syncPastData for asset (" + pAsset.fqsymbol + "), trade result (" + syncSuccess + ") social result (" + socialSuccess + ")");
                return false;
            }

            return true;
        }
            
        /*
        async public Task<bool> refreshAssets(Assets pAssets)
        {
            if (semaphore.CurrentCount == 0)
                return false;

            Log.info("SOURCES", "Refresh assets invoked");

            await semaphore.WaitAsync();

            try
            {
                var assets = await this.synchronizeAssets(pAssets);
          
                foreach (var asset in pAssets.getList(true))
                {
                    var syncPoint = Utils.roundToHour(asset.getSynchronicity()); // asset.lastsync);

                    Log.debug("SOURCES", "Syncing asset (" + asset.fqsymbol + ") state (" + asset.getState().ToString() + ")");

                    if (await this.syncAsset(asset, syncPoint.Value, Settings.USE_SANAPI))
                    {
                        Log.info("SOURCES", "Refresh resulted in new synchronicity (" + asset.getSynchronicity() + ") for (" + asset.fqsymbol + ") with starting syncpoint ("+syncPoint.Value+")");
                        asset.lastsync = asset.getSynchronicity();
                        asset.lastsocialsync = asset.getSynchronicity();
                    }
                    else
                    {
                        Log.warning("SOURCES", "Couldn't refresh trade data for (" + asset.fqsymbol + ")");
                    }                    
                    
                    if (this.db.save(asset))
                    {                        
                        Bus.notify(new AssetUpdate(Cramos.Now(), asset.id), true, false);
                        Log.debug("SOURCES", "Notifying about asset update on (" + asset.fqsymbol + ") having checkpoint (" + asset.getCheckpoint() + ") with (" + asset.getSynchronicity() + ")");
                    }
                }
            }
            catch (Exception e)
            {
                Log.error("SOURCES", "During refresh had exception (" + e.Message + ")", e);

            }
            finally
            {
                semaphore.Release();
            }

            return true;
        }

        */

        async private Task<bool> syncTrades(Asset pAsset, DateTimeOffset pSyncPoint)
        {
            /*
            using (var c = crono.start("TradeSync"))
            {
                //Log.info("SOURCES", "Syncing Trades with syncpoint ("+pSyncPoint+") on asset ("+pAsset.symbol+")");

                try
                {
                    var result = await this.ftx.fetchTrades(pAsset, Utils.roundToDay(pSyncPoint), Cramos.RealNow());

                    if (result == null)
                    {
                        Log.warning("SOURCES", "Couldn't sync trades or candles");
                        return false;
                    }

                    Log.info("HISTORY", "Ingesting ("+result.Count()+") trades for (" + pAsset.symbol+ ")");
                    
                    var trades = result.Select(x => x.ToNew(null)).ToList();
                    
                    Utils.logDistribution(trades);

                    foreach (var trade in trades)
                        pAsset.update(new TradeUpdate(trade, pAsset.getAccount()));

                        //pAsset.history.ingestTrade(trade);

                    /*if (result.Count > 0)
                        pAsset.history.setSynchronicity(result.Max(x => x.datetime), result.Max(x => x.id));


                    
                    var candles = CandleFactory.compile(pAsset, result, 0);



                    /*
                    Log.info("SOURCES", "SyncTrades decided on import for (" + pAsset.fqsymbol + ")");

                    if (this.mod<ETL>().powerWriteTrades(result, false) == false)
                        return false;

                    if (this.mod<ETL>().powerWriteCandles(pAsset, new List<Candle>(candles)) == false)
                        return false;
                    */


            /*
                    Log.debug("IMPORT", "Syncing trades of (" + pAsset.fqsymbol + ") finished and took (" + c.getPrettyRuntime() + ")");
                }
                catch (Exception e)
                {
                    Log.error("SOURCES", "Error during massimport during synctrades on (" + pAsset.fqsymbol + ") with (" + e.Message + ")", e);
                }
            }
            */
            return true;
        }
    }
}
