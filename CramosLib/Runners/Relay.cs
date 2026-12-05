using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Logging;
using FTX.Net;
using FTX.Net.Enums;
using FTX.Net.Objects;
using Newtonsoft.Json;


// https://github.com/JKorf/FTX.Net

namespace Cramos
{
    public class Relay : Cramos
    {

        public static bool FORCE_SYNC = false;

        //public HeartbeatMonitor heartbeatMonitor;

        public Relay(Options pOptions) : base(MODE.RELAY, pOptions)
        {
        }

        async override public Task<bool> init()
        {
            if (await base.init() == false)
                return false;

            return true;
        }

        public override bool receiveUpdate(Update pUpdate)
        {
            if (base.receiveUpdate(pUpdate) == false)
                return false;

            this.heartbeatMonitor.receiveUpdate(pUpdate);

 
            return true;
        }
        async override public Task<bool> start()
        {
            new Thread(async () =>
            {
                try
                {
                    if (await base.start() == false)
                        return;

                    this.heartbeatMonitor = null;//  new HeartbeatMonitor(this, this.receiveTradeUpdate, broadcastOrderUpdates);

                    Log.info("RELAY", "Loading assets and requesting boiler run");

                    if (FORCE_SYNC)
                    {
                        if (await this.mod<Sources>().synchronizeAssets(this.assets) == false)
                            this.exit(Exit.CODES.INCOMPLETE_ASSETS, "Assets couldn't be synchronized");
                    }
                    else
                    {
                        this.assets.preloadAssets(true, false);
                    }

                    /*     this.assets = this.mod<Sources>().prepareForRelay(this.assets);

                         if (this.assets == null)
                             this.exit(Exit.CODES.INCOMPLETE_ASSETS, "Asset prepare exception");*/

                    /*                    if (await this.mod<Exchanges>().getExchangeFor(Exchange.EXCHANGE.FTX).subscribeToOrderUpdates(Settings.DEFAULT_ACCOUNT_KEY, ) == false)
                                            this.exit(Exit.CODES.START_ERROR, "Couldn't subscribe to exchange updates");*/

                    this.mod<Network>().enableAssetTypes(null);

                    if (this.assets.getAll().Count() == 0)
                        this.exit(Exit.CODES.NO_ASSETS);

                    this.heartbeatMonitor = new HeartbeatMonitor(this);

                    Log.trace("ASSETS", "Relay ready with (" + this.assets.getAll().Count() + ") assets");


                    if (this.isTest())
                        this.heartbeatMonitor.preHeatAssets(new List<Asset>() { this.getAssets().get("ICP-PERP") });
                    else
                        this.heartbeatMonitor.preHeatAssets(this.getAssets().getFundamentals());
                    
                    this.mod<Cron>().add(Cron.INTERVAL.Minute, async () => await registerLatencies(), "LatencyMonitor");

                    this.mod<Cron>().add(Cron.INTERVAL.FifteenSeconds, async () =>
                    {
                        await this.heartbeatMonitor.check(true);
                    }, "CheckHeartbeat");


                }
                catch (Exception e)
                {
                    Log.error("RELAY", "Exception during start on RELAY (" + e.Message + ")", e);
                    this.exit(Exit.CODES.EXCEPTION, e.Message);
                }

            }).Start();

            return true;
        }



        public override string getDescription()
        {
            var trades = Counters.get().Trades;

            var assetStreams = this.heartbeatMonitor != null ? this.heartbeatMonitor.getAssetStreams().Count() : 0;
            var orderStreams = this.heartbeatMonitor != null ? this.heartbeatMonitor.getOrderStreams().Count() : 0;

            return "Spooled messages (" + trades + "), asset streams (" + assetStreams + "), account order streams (" + orderStreams + ")";
        }

        public override NodeUpdate getActivityDescription()
        {
            return new NodeUpdate(NodeUpdate.TYPE.UPDATE)
            {
                progress = null,
                planid = null,
            };
        }

        async public Task registerLatencies()
        {
            foreach (var xchg in this.mod<Exchanges>().getExchanges())
            {
                var result = await xchg.Value.getLatencies();
                if (result == null)
                    continue;

                this.db.execute("INSERT into latencies VALUES (@xchg, @created, @max, @min, @mean, @samples)", new
                {
                    xchg = xchg.Key.ToString(),
                    created = Cramos.Now(),
                    max = result.Value.max,
                    min = result.Value.min,
                    mean = result.Value.mean,
                    samples = result.Value.samples
                });
            }
        }


        /*
public override async void manualMarketRefresh()
{
    this.refreshAssets(true).GetAwaiter().GetResult();
}

async public Task refreshAssets(bool pForce = false)
{
    try
    {

        var start = Utils.roundToDay(Cramos.RealNow()).AddDays(-1);

        Log.info("RELAY", "Refresh assets & boiler invoked with start ("+start+")");

        if (await this.mod<Sources>().refreshAssets(this.assets)==false)
            Log.warning("RELAY", "Refresh on assets failed");

        var date = Cramos.RealNow().ToString("dd-MM-yy_HHmm");

        var tradeIMPORTER = Import.spawn(new Params()
        {
            workitems = this.getAssets().getSymbols(false),
            livelog = this.isTest(),
            import = true,
            social = true,
            logfile = "/tmp/AutoIMPORTER-"+date,
            start = start,
            audit = this.isTest()

        }, "AutoIMPORTER");


  /*      var socialIMPORTER = IMPORTER.spawn(new Params()
        {
            workitems = this.getAssets().getSymbols(false),
            livelog = this.isTest(),
            social = true,
            logfile = "/tmp/AutoIMPORTERWithSocial-" + date,

        }, "AutoIMPORTERWithSocial");

        *//*
        var boiler = Boiler.spawn(new Params()
        {
            workitems = this.getAssets().getSymbols(false),
            livelog = this.isTest(),
            logfile = "/tmp/AutoBoiler-" + date,
            start = start,
            audit = this.isTest()
        }, "AutoBoiler");


        tradeIMPORTER.start(boiler);

    }
    catch (Exception e)
    {
        Log.warning("DATA", "Error during refresh of market data");
    }

    return;
}*/
    }
}
