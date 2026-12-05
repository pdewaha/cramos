using Dapper;
using Dapper.Contrib.Extensions;
using Google.Protobuf.WellKnownTypes;
using MathNet.Numerics;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;

namespace Cramos.Commands
{
    public class repo : Command
    {
        public override string howto()
        {
            return @"
Manage raw datasets


1) repo populate: Fill rawasset tables with exchange symbols available from tardis          [OK]
2) By sql update rawasset.download to true to enable downloading datasets
3) By sql update rawasset.state to disable to mask unwanted assets
4) Download with repo tardis                                                                [NOK]    
5) repo clean: Scans dataset files for inconsistencies, and delete errorenous files         [OK]
6) repo check: Scans for logical holes or stale datasets                                    [OK] but holes are ok
//7) assets sync: Allocates real asset objects from exchangeclients                           [NOK]
8) repo sets: Visualise current state of rawassets with errors                              [NOK]
9) repo syncassets: Sets real asset table in line with current healthy rawassets            [NOK]

Tips: For repo tardis sync & direct compile in one, use 'deploy prepare' in console
";
        }

        public override void help()
        {
            Log.console("repo download #Threads Dryrun<Y/N> // Leech tardis datasets");
            Log.console("repo check // show datasets in repo missing or not up to date");
            Log.console("repo fetch // download payload from production");
            Log.console("repo syncassets // whitelist & enable assets based on repo");
            Log.console("repo sets [PATTERN, DEF='whitelisted']");
            Log.console("repo sets errors // shows only erroneous datasets");
            Log.console("repo populate // populates the rawassets");
            Log.console("repo clean [DEEPCHECK:y/n] [threads#] [PATTERN:*] // analyse raw datasets for integrity");
        }

        async public Task<bool> populate(string pPattern = null)
        { 
            var assets = new string[] { "M6E" };

            var exchanges = new string[] { "CME" }; //"kraken", "kucoin", "bitfinex", "bitfinex-derivatives", "okex-futures", "okex", "gate-io-futures", "gate-io" };

            Log.console("Synching rawassets with exchanges");
            
            var dm = new DataSetManager();


            Log.console("Manually inserting M6E.FUT");

            // var result = await dm.syncRawAssets(assets, exchanges);

            // Log.console("Added ("+result.Count+") new raw assets");

            //.Date
            var ra = new RawAsset()
            {
                type = "FUTURE",
                exchange = CMEExchangeClient.EXCHANGE.CME.ToString(),
                symbol = "M6E.FUT",
                start = new DateTimeOffset(2020, 12, 15, 0, 0, 0, TimeSpan.Zero),
                stop = new DateTimeOffset(2025, 12, 31, 0, 0, 0, TimeSpan.Zero),
                historisation = false,
                downloads = false,
                compilation = true
            };

    
            Cramos.get().db.upsert(ra);
    

            return true;
        }

        async private Task<Assets> reloadBy(params string[] pFilter)
        {
            var assets = await this.preload(pFilter);

            if (assets == null)
                throw new Fail("Can't find assets");

          //  Log.console("Assets loaded: " + string.Join(", ", assets.getSelected().ToSymbols(true)));

            return assets;
        }


        async public Task<bool> sets(string pPattern = "whitelisted")
        {
            var errors = pPattern.ToLower() == "errors";
            if (errors)
                pPattern = "*";

            var assets = await this.preload(pPattern);

            if (assets == null) 
                throw new Fail("Can't find assets to follow");

            Log.console("Assets selected: " + string.Join(", ", assets.getSelected().ToSymbols()));

            var m = new Matrix(14, false);

            double tp = 0;
            int count = 0, complete=0, working=0, waiting=0;

            Log.console("####################");

            foreach (var asset in assets.getSelected())
            {
                var item = asset.rawAsset;

                if (item==null || (errors && item.errors == null))
                    continue;

                var up2date = item.snapshot.HasValue && (Cramos.RealNow()-item.snapshot.Value).TotalDays<=3;

                m.add("SYM", item.id, 26);
                
                if (errors == false)
                {
                    m.add("TYPE", item.type, 14);
                    //                m.add("ENABLED", item.isEnabled ? "" : "N", 13);
                    //                m.add("WHITELISTED", item.isWhitelisted ? "" : "N", 13);

                    m.add("UP2DATE", up2date ? "" : "N", 12);

                    double progress = double.NaN;
                    if (item.snapshot.HasValue && item.datastart.HasValue && item.datastop.HasValue)
                    {
                        progress = (item.snapshot.Value-item.datastart.Value)/(item.datastop.Value - item.datastart.Value);
                        tp += progress;

                        if (progress == 1)
                            complete++;
                        else {
                            if (progress > 0)
                                working++;
                            else
                                waiting++;
                        }
                    } else
                        waiting++;

                    m.add("PROGRESS", double.IsNaN(progress) ? "N/A" : progress.Percent(0), 16);
                    m.add("SNAPSHOT DATE", item.snapshot.HasValue ? item.snapshot.Value.R(false) : "<none>", 16);
                    m.add("RAWDATA START", item.datastart.HasValue ? item.datastart.Value.R(false) : "<none>", 16);
                    m.add("RAWDATA STOP", item.datastop.HasValue ? item.datastop.Value.R(false) : "<none>", 16);
                }
                m.add("STATE", (item.state).ToString(), 16);
                m.add("ERRORS", item.errors ==null ? "" : (item.errors.Replace("\n", "#")).Truncate( errors ? 115 :55), errors ? 120 : 60);
                count++;
            }

            m.printVertical(x => Konsole.info(x), null, true);

            Log.console("Complete: " + complete, true, false);
            Log.console("Working: " + working, true, false);
            Log.console("Waiting: " + waiting, true, false);

            Log.console("Progress: " + (tp/(double)count).Percent(0), true, false);

            Log.console("Count: " + count + "\n", true, false);


            return true;

        }
        async public Task<bool> download(string pThreads="1", string pDryRun="false")
        {

            Log.console("Not implemented yet with databento");

            return false;

            this.Assert(Utils.isNumeric(pThreads) == false, "Please provide number of concurrent threads as first parameter");

            var threads= Int32.Parse(pThreads);

            this.Assert(threads < 1, "Please provide a reasonable number of threads");

            if (this.cramos.isTest()==false)
                throw new Fail("Env (" + this.cramos.environment + ") not supported");

            if (this.requestConfirm("Are you sure to leech") == false)
                return true;

            Task.Run(async () => {
                var leecher = new Repo(pDryRun.matchYes());

                await leecher.start(threads);

               // await check();
            });

            return true;
        }


        async public Task<bool> fetch()
        {

            if (Syncher.syncRepository(Cramos.ENV.PROD) == false)
                Log.error("ASSETS", "Failed synching remote repo");
            else
                Log.info("ASSETS", "Successfully synched remote repo");

            return true;
        }

        async public Task<bool> clean(string pDeepCheck = "f", string pThreads = "1", string pPattern="*")
        {
            this.Assert(Utils.isNumeric(pThreads)==false, "Invalid thread number");

            var threads = int.Parse(pThreads);

            Log.console("Starting cleaning with deep check ("+pDeepCheck.matchYes()+") using ("+threads+")");
            
            Task.Run(() =>
            {
                var repo = new Repo(false);
                repo.clean(pDeepCheck.matchYes(), threads, pPattern);
            });

            return true;
        }

        async public Task<bool> check(string pDeepCheck="f")
        {
            
            if (this.cramos.isTest() == false)
                throw new Fail("Env (" + this.cramos.environment + ") not supported");

            if (this.requestConfirm("Are you sure to check repository (takes a while)") == false)
                return true;
             
            var leecher = new Repo(false);

            Log.console("Analyzing repository, remember to clean");

            Task.Run(async () =>
            { 
                var result = await leecher.analyze(-2);

                this.setState(RawAsset.STATE.OK, result.list);

                Log.info("CACHER", "Missing (" + result.missing.Count() + "): " + result.missing.Select(x=>x.ToString()).limit(999) + "\n");
                this.setState(RawAsset.STATE.MISSING, result.missing);

                Log.info("CACHER", "Incomplete (" + result.incomplete.Count() + "): " + result.incomplete.Select(x => x.ToString()).limit(999)+"\n");
                this.setState(RawAsset.STATE.INCOMPLETE, result.incomplete);

                Log.info("CACHER", "Stale (" + result.stale.Count() + "): " + result.stale.Select(x => x.ToString()).limit(999) + "\n");
                this.setState(RawAsset.STATE.STALE, result.stale);

                Log.info("CACHER", "Total assets (" + result.list.Count() + ")\n");
            });
            
            return true;
        }


        private void setState(RawAsset.STATE pState, List<RawAsset> pAssets)
        {
            foreach (var ra in pAssets)
                Cramos.get().db.connection.Execute("UPDATE rawasset set state=@state where id=@id", new { state = (int)pState, id = ra.id });
        }

        async public Task<bool> syncassets()
        {

            if (this.cramos.isTest() == false)
                throw new Fail("Env (" + this.cramos.environment + ") not supported");

            if (this.requestConfirm("Are you sure to sync assets to repository") == false)
                return true;

            var leecher = new Repo(false);

            Log.console("Analyzing repository");

            Task.Run(async () =>
            {
                var result = await leecher.analyze(-5);

                foreach (var item in result.list)
                {
                    //Log.debug("REPO", "Whitelisting & Enabled (" + item + ")");
                    if (item.ToFQSymbol()!=null)
                        this.setProperty(item.ToFQSymbol(), true, Cramos.ENV.TEST, Asset.FLAGS.ENABLED | Asset.FLAGS.WHITELISTED);
                }

                var blacklist = result.missing;
                blacklist.AddRange(result.incomplete);
                blacklist.AddRange(result.ignored);
                blacklist.AddRange(result.list.Where(x => x.compilation == false).ToList());

                foreach (var item in blacklist)
                {
                    Log.debug("REPO", "Blacklisting (" + item + ")");

                    if (item.ToFQSymbol() != null)
                        this.setProperty(item.ToFQSymbol(), false, Cramos.ENV.TEST, Asset.FLAGS.ENABLED | Asset.FLAGS.WHITELISTED);
                }

            });


            return true;
        }

    }
}