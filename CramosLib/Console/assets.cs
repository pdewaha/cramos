using Dapper;
using Google.Protobuf.WellKnownTypes;
using MathNet.Numerics;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;

namespace Cramos.Commands
{
    public class assets : Command
    {
        public override void help()
        {
            Log.console("assets show");
            Log.console("assets show [PATTERN] <OnlyBlocked:true|false>");
            //Log.console("assets state [PATTERN ");
            Log.console("assets whitelist [symbol] true|false <all|test|lab|prod>");
            Log.console("assets fundamental [symbol] true|false <all|test|lab|prod>");
            Log.console("assets logged [symbol] true|false <all|test|lab|prod>");
            Log.console("assets enabled [symbol] true|false <all|test|lab|prod>");
            Log.console("assets symbols");
            Log.console("assets check <PATTEN1, <PATTERN2, ...>>");
            Log.console("assets inspect <PATTERN1 <PATTERN2, ...>>");
            Log.console("assets follow <PATTERN1 <PATTERN2, ...>>");
            Log.console("assets unfollow <ENV>");
            Log.console("assets candles <PATTERN>");
            Log.console("assets slogs [PATTERN] // inspect streamlog for");
            Log.console("assets reload [PATTERN] // reload assets from db");
            Log.console("assets sync // create assets objects synched with exchanges");
        }

        /*
        async public Task<bool> symbols()
        {
            var assets = this.cramos.getAssets().getSelected();

            var blacklisted = assets.Where(x => !x.isWhitelisted).Select(x => x.symbol).ToList();
            var defects = assets.Where(x =>  !x.isSane).Select(x => x.symbol).ToList();
            var fundamental = assets.Where(x => x.isFundamental).Select(x => x.symbol).ToList();

            Log.console("\nBlacklisted:\n" + blacklisted.limit(999) + "\n\n", true, false);
            Log.console("Declared defective:\n" + defects.limit(999) + "\n\n", true, false);
            Log.console("Fundamental & healthy:\n" + fundamental.limit(999) + "\n\n", true, false);

            return true;
        }
        */

        async public Task<bool> sync()
        {

            Log.console("Assets contains (" + this.cramos.getAssets().getAll().Count() + ") qualified elements, synchronizing now");

            await this.cramos.mod<Sources>().synchronizeAssets(this.cramos.getAssets());

            Log.console("\nDone\n");
            return true;
        }

        async public Task<bool> unfollow()
        {

            if (this.cramos.mod<Relay>().isStreamActive())
            {
                this.cramos.mod<Relay>().stopStream();
                Log.console("Stopped following", false);
            }
            else
                Log.console("Nothing to unfollow", false);

            return true;
        }


        async public Task<bool> follow(string pPattern)
        {
            var assets = await this.preload(pPattern);

            if (assets == null)
                throw new Fail("Can't find assets to follow");

            Log.console("Assets selected: " + string.Join(", ", assets.getSelected().ToSymbols()));

            if (this.cramos.mod<Relay>().isActive())
            {
                this.cramos.mod<Relay>().stopStream();
                await Task.Delay(1000);
            }

            await new ConsoleAssetFollower().start(assets);

            //  var lasttrades = assets.get("DOTUSDT").history.trades.getRawBuffer().Select(x=>x.datetime).ToList();

            return true;
        }

        async public Task<bool> check(params string[] pFilter)
        {
            var assets = await this.preload(pFilter);

            if (assets == null)
                throw new Fail("Can't find assets");

            if (await this.cramos.mod<AssetLoader>().loadAssets(assets, false, null) == null)
                throw new Fail("Couldn't load data for assets");

            foreach (var asset in assets.getSelected())
            {
                if (asset.checkForCompleteness(true))
                    Log.info("CONSOLE", "Success on completeness check (" + asset.fqsymbol + ")");
                else
                    Log.warning("CONSOLE", "FAILED on completeness check (" + asset.fqsymbol + ")");
            }

            return true;
        }



        async public Task<bool> logged(string pFilter, string pEnabled = "y", string pEnv = "test")
        {
            return await this.setProperty(pFilter, pEnabled, pEnv, Asset.FLAGS.LOGGED);
        }

        async public Task<bool> fundamental(string pFilter, string pEnabled = "y", string pEnv = "test")
        {
            return await this.setProperty(pFilter, pEnabled, pEnv, Asset.FLAGS.FUNDAMENTAL);
        }

        async public Task<bool> whitelist(string pFilter, string pEnabled = "y", string pEnv = "test")
        {
            return await this.setProperty(pFilter, pEnabled, pEnv, Asset.FLAGS.WHITELISTED);
        }

        async public Task<bool> enabled(string pFilter, string pEnabled = "y", string pEnv = "test")
        {
            return await this.setProperty(pFilter, pEnabled, pEnv, Asset.FLAGS.ENABLED);
        }

        /*
        async public Task<bool> slogs(string pFilter = "*")
        {
            var defects = new List<Asset>();
            var assets = await this.reloadBy(pFilter);

            var m = new Matrix(14, false);
            DateTimeOffset? maximum;
            int count = 0;
            foreach (var asset in assets.getSelected())
            {
                if (asset.isWhitelisted == false)
                    continue;

                int slogs = 0;
                
                //var lastsync = asset.getLatestSnapshot(400);
                //asset.load(lastsync);
                
                
                if (lastsync.HasValue == false)
                {
                    defects.add(asset);
                    continue;

                }


                bool complete = true;
                var iterator = lastsync.Value.AddDays(1);
                while (iterator <= Utils.roundToDay(Cramos.RealNow()))
                {
                    var result = LeecherEXUWriter.read(asset, iterator);
                    if (result != null)
                    {
                        try
                        {
                            slogs++;
                            foreach (var item in result)
                                asset.receiveData(item);
                        }
                        catch (NonData e)
                        {
                            complete = false;
                        }
                    }
                    iterator = iterator.AddDays(1);
                }

                complete = complete && asset.history.checkForCompleteness(false, true);

                m.add("SYM", asset.getFQSymbol(), 16);
                m.add("ENABLED", asset.isEnabled ? "" : "N", 10);
                m.add("STATE", complete ? "OK" : "DEFUNCT", 10);
                m.add("SYNC", lastsync.Value.R(false), 16);
                m.add("SLOGS", slogs.ToString(), 10);
                m.add("MIN", asset.minimum.HasValue ? asset.minimum.Value.R(false) : "<none>", 16);
                m.add("MAX", asset.maximum.HasValue ? asset.maximum.Value.R(true, true) : "<none>", 25);

                count++;
            }

            Log.console("\n", true, false);
            m.printVertical(x => Konsole.info(x), null, true);

            Log.console("\nDefects: " + defects.Select(x => x.fqsymbol).ToArray().limit(8888), true, false);

            return true;
        }*/

        async public Task<bool> reload(string pFilter = "*")
        {
            Log.console("Reloading assets");

            this.reloadBy(pFilter);

            return true;
        }

        async public Task<bool> show(string pFilter = "*", string pBlockedOnly = "No")
        {
            var defects = new List<Asset>();
            var assets = await this.reloadBy(pFilter);

            Log.console("Loading..");

            Task.Run(async () =>
            {
                var m = new Matrix(14, false);

                int count = 0;
                Log.console("####################");
                foreach (var item in assets.getSelected())
                {
                    if (pBlockedOnly.matchYes() && item.isWhitelisted && item.isSane)
                        continue;

                    if (item.isWhitelisted == false)
                        continue;

                    if (item.snapshot.HasValue == false)
                    {
                        Log.debug("ASSETS", "No lastsync for (" + item.getFQSymbol() + ")");
                        defects.Add(item);
                    }
                    else
                    {

                        item.load(item.snapshot);

                        var min = item.minimum.HasValue ? item.minimum.Value.R(false) : "<none>";
                        var max = item.maximum.HasValue ? item.maximum.Value.R(false) : "<none>";

                        m.add("SYM", item.getFQSymbol(), 16);
                        m.add("TYPE", item.getType().ToString(), -1);
                        m.add("PRICE", item.price.R());
                        m.add("ENABLED", item.isEnabled ? "" : "N");
                        m.add("SOCIAL", item.slug != null ? "" : "N");
                        m.add("SANE", item.isSane ? "" : "N");
                        m.add("WHITELISTED", item.isWhitelisted ? "" : "N");
                   //     m.add("STATE", item.history.checkForCompleteness(false, true) ? "OK" : "DEFUNCT", 10);
                        m.add("SYNC", item.snapshot.Value.R(false), 16);
                        m.add("HISTMIN", item.minimum.HasValue ? item.minimum.Value.R(false) : "<none>", 16);
                        m.add("HISTMAX", item.maximum.HasValue ? item.maximum.Value.R(false) : "<none>", 16);

                        if (item.isSane == false)
                            defects.Add(item);
                    }
                    count++;
                }

                Log.console("\n", true, false);

                m.printVertical(x => Konsole.info(x));

                Log.console("\nDefects: " + defects.Select(x => x.fqsymbol).ToArray().limit(8888), true, false);

                Log.console("\nTotal assets Count (" + count + ") with defect (" + defects.Count + ")\n", true, false);
            });

            return true;
        }


        async public Task<bool> inspect(string pFilter = "*")
        {
            var assets = await this.reloadBy(pFilter);

            Log.console("Inspecting..");

            Task.Run(async () =>
            {
                var m = new Matrix(11, false);
                foreach (var item in await this.cramos.mod<AssetLoader>().loadAssets(assets, false, null))
                {/*
                    var latest = item.history.last.serverDateTime;

                    var c15s = item.history.getDepth(Candles.RES.I_15s);
                    var c1m = item.history.getDepth(Candles.RES.I_1m);
                    var c5m = item.history.getDepth(Candles.RES.I_5m);
                    var c15m = item.history.getDepth(Candles.RES.I_15m);
                    var c1h = item.history.getDepth(Candles.RES.I_1h);
                    var c1d = item.history.getDepth(Candles.RES.I_1d);

                    m.add("SYM", item.getFQSymbol(), 16);
                    m.add("PRICE", item.price.R());
//                    m.add("DEFECT", item.history.checkForCompleteness(false, true) ? "" : "Y");
                    m.add("MIN", item.minimum.HasValue ? item.minimum.Value.R(false) : "<none>", 16);
                    m.add("MAX", latest.R(), 16);
                    m.add("UP2DATE", (Cramos.RealNow() - latest).TotalMinutes < 2 ? "Y" : "N", 12);


  //                  m.add("#Trades", item.history.getDepth(Candles.RES.DATAPOINTS).R());
                    m.add("#1d", c1d.R());
                    m.add("#1h", c1h.R());
                    m.add("#5m", c5m.R());
                    m.add("#15m", c15m.R());
                    m.add("#1m", c1m.R());
                    m.add("#15s", c15s.R());*/
                }

                Log.console("", true, false);
                m.printVertical(x => Konsole.info(x));
                Log.console("", true, false);
            });

            return true;
        }

        async public Task<bool> candles(string pFilter)
        {
            var assets = await this.reloadBy(pFilter);

            if (await this.cramos.mod<AssetLoader>().loadAssets(assets, false, null) == null)
                throw new Fail("Couldn't load data for assets");

            var m = new Matrix(14, false);

            int count = 0;
            /*
            foreach (var asset in assets.getSelected(Asset.FLAGS.WHITELISTED))
            {

                Log.console(asset.fqsymbol + "\tPrice: " + (asset.price.ToString()) + "\tLastReading: " + asset.instrumentMng.last.serverDateTime + "\t" + (asset.isEnabled ? "ENABLED" : "DISABLED" + "\n\n"));
                
                foreach (var candles in asset.instrumentMng.active.candles.Values)
                {

                    var kpis = new Matrix();
                    var kline = new Matrix();

                    Log.console("\n" + candles.res.ToString() + "\n");

                    for (var i = 0; i < 10; i++)
                    {
                        var candle = candles.Last(i);
                        if (candle != null)
                        {
                            var date = candle.start.R();

                            kline.add("date", date, 16);
                            kline.add("O", candle.Open.R());
                            kline.add("H", candle.High.R());
                            kline.add("L", candle.Low.R());
                            kline.add("C", candle.Close.R());
                            kline.add("VOL", candle.Volume.R(), 16);

                            foreach (var item in System.Enum.GetValues(typeof(Features.Computed)).Cast<Features.Computed>())
                            {
                                var mn = candle.metrics[item];
                                kline.add(item.ToString() + "Val", mn.mean.R() + "" + mn.count);
                                kline.add(item.ToString() + "#", mn.count);
                            }

                            /*
                            if (candle.macroMetrics != null)
                            {
                                kpis.add("Date", date.print());
                                kpis.addFrom<Metrics, double>(candle.microMetrics, x => ((double)x).print(20));
                            }*/
            /*
                    }
                }  

            kline.printVertical(x => Log.console(x));

                if (candles.res.Equals(Candles.RES.I_1d) || candles.res.Equals(Candles.RES.I_1h))
                    kpis.printHorizontal(x => Log.console(x));
            }
            return true;
        } */

            return true;
        }
    }
}