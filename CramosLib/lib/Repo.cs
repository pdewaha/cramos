using Cramos.Commands;
using CryptoExchange.Net;
using CsvHelper;
using CsvHelper.Configuration;
using Databento.Client.Dbn;
using MemoryPack;
using MemoryPack.Compression;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SkiaSharp;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using Tensorboard;
using Terminal.Gui;
using static Cramos.Pump;
using static System.Net.WebRequestMethods;

namespace Cramos
{
    public class Repo
    {
        private bool dryRun;

        private int fetched, skipped, failed;

        private TardisAPI api;
        private const string obMode = Settings.OrderBookModus == Settings.OB_MODE.MBP1 ? "mbp-1" : "mbo";

        public Repo(bool pDryRun = false)
        {

            this.dryRun = pDryRun;
            this.api = new TardisAPI(null, Cramos.get().config.tardisEndpoint, Cramos.get().config.tardisDevAPIKey);
        }

        async public Task<(List<RawAsset> missing, List<RawAsset> stale, List<RawAsset> list, List<RawAsset> incomplete, List<RawAsset> ignored)> analyze(int pBackExpections = -1)
        {
            var missing = new List<RawAsset>();
            var notrecent = new List<RawAsset>();
            var list = new List<RawAsset>();
            var incomplete = new List<RawAsset>();
            var ignored = new List<RawAsset>();
            var dm = new DataSetManager();

            Log.info("LEECHER", "Fetching pairs");

            var pairs = dm.getPairs();

            Log.info("LEECHER", "Looking for " + pairs.GroupBy(x => x.exchange).Select(x => x.Key + ": " + x.Count()).limit(99));

            //pairs = pairs.Where(x => x.exchange == "binance-futures").ToList();

            foreach (var item in pairs)
            {
                 
                if (item.state==RawAsset.STATE.DISABLED)
                {
                    ignored.Add(item);
                    continue;
                }
                    
                item.state = RawAsset.STATE.OK;

                item.datastart= findOldest(item);

                if (item.datastart.HasValue == false)
                {
                    Log.debug("LEECHER", "First dataset missing for (" + item.symbol + ") on exchange (" + item.exchange + ")");
                    missing.Add(item);
                    item.state = RawAsset.STATE.MISSING;
                    continue;
                }
                    else
                        list.Add(item);

                var today = Utils.roundToDay(Cramos.RealNow().AddDays(pBackExpections));

                var tmp = item.datastart;
                while (tmp < today)
                {
                    
                    tmp = tmp.Value.AddDays(1);

                    var path = pathFor(item.exchange, item.symbol, tmp.Value, obMode);

                    if (System.IO.File.Exists(path) == false)
                    {
                        Log.debug("LEECHER", "Dataset missing for (" + item.symbol + ") on exchange (" + item.exchange + ") for (" + tmp.Value.R() + ")");

                        if (item.state == RawAsset.STATE.OK)
                        {
                            item.state = RawAsset.STATE.STALE;
                            break;
                        }

                    }
                    else
                    {
                        if (item.state == RawAsset.STATE.STALE)
                        {
                            item.state = RawAsset.STATE.INCOMPLETE;
                            break;
                        }
                    }                    
                        
                        /*
                    foreach (var feed in item.getValidCSVs()) {

                        var localFile = Repo.pathFor(item.exchange, item.symbol, tmp.Value, feed);

                        if (System.IO.File.Exists(localFile) == false)
                        {
                            Log.debug("LEECHER", "Dataset missing for (" + item.symbol + ") on exchange (" + item.exchange + ") for (" + tmp.Value.R() + ") for (" + feed + ")");

                            if (item.state == RawAsset.STATE.OK)
                            {
                                item.state = RawAsset.STATE.STALE;
                                break;
                            }
                            
                        } else
                        {
                            if (item.state == RawAsset.STATE.STALE)
                            {
                                item.state = RawAsset.STATE.INCOMPLETE;
                                break;
                            }
                        }
                    }*/
                }

                item.datastop = findMostRecent(item);

                Cramos.get().db.upsert(item);

                if (item.state==RawAsset.STATE.STALE)
                    notrecent.Add(item);

                if (item.state == RawAsset.STATE.INCOMPLETE)
                    incomplete.Add(item);
            }
             
            return (missing.DistinctBy(x=>x.ToFQSymbol()).ToList(), notrecent.DistinctBy(x => x.ToFQSymbol()).ToList(), list.DistinctBy(x => x.ToFQSymbol()).ToList(), incomplete.DistinctBy(x => x.ToFQSymbol()).ToList(), ignored);

        }
        // delete non gz files
        async public void clean(bool pDeepVerification, int pTasks = 1, string pPattern="*")
        {

            var pattern = pPattern.Replace("*", "");
            var storage = Cramos.get().mod<Storage>();
            var exchanges = storage.getDirectoriesInFolder("storage");
            var listing = exchanges.SelectMany(x => Directory.GetDirectories(x)).ToList();
            var data = listing.ToList();

            Log.info("REPO", "Found files ("+data.Count+") to analyze");

            var dm = new DataSetManager();

            Log.info("LEECHER", "Fetching pairs");

            var pairs = dm.getPairs();

            var queue = new ConcurrentQueue<string>(data);

            var tasks = new Task[pTasks];
             
            for (int i = 0; i < tasks.Length; i++)
            {
                tasks[i] = Task.Factory.StartNew(() =>
                {
                    while (queue.Count > 0)
                    {
                        string folder;
                        if (queue.TryDequeue(out folder) == false)
                            continue;

                        Log.debug("REPO", "Scanning: " + folder);

                        var files = Directory.GetFiles(folder).Select(x => Path.GetFileName(x)).Where(x => x.EndsWith(".dbn.zst")).OrderBy(x=>x);
                        int i = 0;

                        var hitData = false;
                        foreach (var entry in files)
                        {

                            var file = folder + Path.DirectorySeparatorChar + entry;

                            if (file.ToLower().Contains(pPattern.ToLower()) == false && pPattern!="*")
                                continue;

                            Log.info("REPO", ((double)i++/(double)files.Count()).Percent()+": "+file);

                            if (Utils.isDBN(file,  pDeepVerification) == false)
                            {
                                Log.warning("REPO", "File not a valid DBN: " + entry);
                                System.IO.File.Delete(file);
                            }
                            else 
                                hitData = true;
                        }
                    }
                });
            }

            Task.WaitAll(tasks);

          

            Log.console("Done..");
        }

        public static bool verifyIntegrity(string pPath, bool pCheckEmptiness, bool pDeepVerification)
        { 
            try
            {

                if (Utils.isDBN(pPath, pDeepVerification) == false)
                    return false;

                if (pDeepVerification == false)
                    return true;
             
/*                if (pPath.Contains("trades.csv"))
                    return Repo.unwrap(pPath).checkIntegrity<TardisCSVTrades>();

                if (pPath.Contains("quotes.csv"))
                    return Repo.unwrap(pPath).checkIntegrity<TardisCSVQuotes>();

                if (pPath.Contains("liquidations"))
                    return Repo.unwrap(pPath).checkIntegrity<TardisCSVLiquidations>();

                if (pPath.Contains("incremental_book_L2.csv"))
                    return Repo.unwrap(pPath).checkIntegrity<TardisCSVOrderbook>();

                if (pPath.Contains("derivative_ticker.csv"))
                    return Repo.unwrap(pPath).checkIntegrity<TardisCSVDerivativeTicker>();

                if (pPath.Contains("disconnects.csv"))
                    return Repo.unwrap(pPath).checkIntegrity<TardisCSVDisconnect>();*/

            }
            catch (Exception e)
            {
                return false;
            }

            return true;
        }

        async public Task start(int pClients = 1)
        {

            var dm = new DataSetManager();

            var pairs = dm.getPairs().Where(x=>x.state!=RawAsset.STATE.DISABLED).ToList();

            Log.info("LEECHER", "Pumping data from tardis over (" + pairs.Count() + ") assets with (" + pClients + ") clients in dryrun (" + this.dryRun + ")");

            Log.info("LEECHER", "Have following exchange distribution: " + pairs.GroupBy(x => x.exchange).Select(x => x.Key + ": " + x.Count()).limit(99));
             

            pairs.Shuffle();

            var queue = new ConcurrentQueue<RawAsset>(pairs.Where(x => x.downloads));
            var tasks = new Task[pClients];

            var totalSize = queue.Count();

            for (int i = 0; i < pClients; i++)
            {
                tasks[i] = Task.Factory.StartNew(async () =>
                {
                    while (queue.Count > 0)
                    {
                        RawAsset tmp = null;
                        if (queue.TryDequeue(out tmp))
                        {
/*                            if (tmp.exchange == "BBS" || tmp.exchange == "bybit-spot")
                                continue;*/

                            Log.info("LEECHER", "Pumping (" + tmp.symbol + ") on exchange (" + tmp.exchange + ") with remaining queue size (" + queue.Count() + "/" + totalSize + ")");


                            await this.execute(tmp);
                        }
                    }
                });
            }

            Task.WaitAll(tasks);

            Log.info("LEECHER", "Leecher done with (" + fetched + ") fetched, (" + skipped + ") skipped and (" + failed + ") failed");
        }

        private static DateTimeOffset getStartDateFor(RawAsset pA)
        {
            var startDate = Utils.Max(pA.start, new DateTimeOffset(Settings.DATASET_OLDEST_SCAN_START, 01, 1, 0, 0, 0, TimeSpan.Zero)).Value;

            //startDate = Utils.Max(startDate, pA.isFuture ? new DateTimeOffset(2021, 11, 26, 0, 0, 0, TimeSpan.Zero) : new DateTimeOffset(2022, 01, 15, 0, 0, 0, TimeSpan.Zero)).Value;

            return startDate;
        }
        async private Task<bool> execute(RawAsset pAsset)
        {  

            var startDate =  findOldest(pAsset);
            if (startDate.HasValue == false)
            {
                Log.error("REPO", "No datasets found for (" + pAsset.symbol + "@" + pAsset.exchange + ")");
                return false;
            }

            var csvs = pAsset.getValidCSVs(true);

            if (pAsset.isFuture)
            {
                if (csvs.Contains("liquidations"))
                    this.pump<TardisCSVLiquidations>(pAsset.exchange, pAsset.symbol, startDate.Value, "liquidations");

                if (csvs.Contains("derivative_ticker"))
                    this.pump<TardisCSVDerivativeTicker>(pAsset.exchange, pAsset.symbol, startDate.Value, "derivative_ticker");
            }

            if (csvs.Contains("incremental_book_L2"))
                this.pump<TardisCSVOrderbook>(pAsset.exchange, pAsset.symbol, startDate.Value, "incremental_book_L2");

            if (csvs.Contains("quotes"))
                this.pump<TardisCSVQuotes>(pAsset.exchange, pAsset.symbol, startDate.Value, "quotes");

            if (csvs.Contains("trades"))
                this.pump<TardisCSVTrades>(pAsset.exchange, pAsset.symbol, startDate.Value, "trades");

            return true;
        }

        private async Task<bool> pump<T>(string pExchange, string pID, DateTimeOffset pStartDate, string pType) where T : TardisCSVEntry
        {
            try
            {
                var start = Utils.roundToDay(pStartDate);
                var stop = Cramos.RealNow().AddDays(-2);
                if (Cramos.RealNow().UtcDateTime.Hour >= 17)
                    stop = Cramos.RealNow().AddDays(-1);

                while (start < stop)
                {
                    await this.fetchCSV<T>(pExchange, pID, start, pType);
                    start = start.AddDays(1);
                }
            }
            catch (Exception e)
            {
                Log.file("dscacher", "Caught exception (" + e.Message + ")");
                Log.error("LEECHER", "Caught exception (" + e.Message + ")", e);
            }

            return true;
        }



        async public Task<bool> fetchDBN<T>(string pExchange, string pSymbol, DateTimeOffset pDay, string pType) where T : TardisCSVEntry
        {
         


            return true;
        }

        async public Task<bool> fetchCSV<T>(string pExchange, string pSymbol, DateTimeOffset pDay, string pType) where T : TardisCSVEntry
        {
            var host = "https://datasets.tardis.dev";

            var year = pDay.Year;
            var month = pDay.Month.ToString().PadLeft(2, '0');
            var day = pDay.Day.ToString().PadLeft(2, '0');

            var url = "/v1/" + pExchange + "/" + pType + "/" + year + "/" + month + "/" + day + "/" + HttpUtility.UrlEncode(pSymbol) + ".csv.gz";
            var localFile = Repo.pathFor(pExchange, pSymbol, pDay, pType);

            if (System.IO.File.Exists(localFile))
            {
                //     Log.debug("LEECHER", "Dataset already existed ("+url+")");
                skipped++;
                return true;
            }

            fetched++;

            var directory = Path.GetDirectoryName(localFile);

            if (Directory.Exists(directory) == false)
                Directory.CreateDirectory(directory);

            if (dryRun)
                return true;

            //   Log.info("LEECHER", "Trying to leech: " + url);

            var size = api.downloadUsingCurl(host, url, localFile);

            if (size == 0)
            {
                Log.error("LEECHER", "Leeching failed on: " + url);
                failed++;
                Log.file("dscacher", "Couldn't download (" + url + ")");

                throw new Exception("Couldn't fetch (" + url + ")");
            }

            Log.info("LEECHER", "Leeched (" + Utils.memPretty(size) + "): " + url);

         
            return true;
        }

        public static DateTimeOffset? findOldest(RawAsset pAsset)
        {

            var start = getStartDateFor(pAsset);


            while (Utils.isDBN(pathFor(pAsset.exchange, pAsset.symbol, start, obMode)) == false)
            {
                start = start.AddDays(1);

                if (start >= Utils.roundToDay(Cramos.RealNow()))
                    return null;
            }


            Log.debug("REPO", "Found oldest (" + start.R() + ") for asset ("+pAsset.ToFQSymbol()+")");

            return start;
        }

        public static DateTimeOffset? findMostRecent(RawAsset pAsset)
        {

            var edge = Cramos.RealNow().AddDays(-1);

            
            while (Utils.isDBN(pathFor(pAsset.exchange, pAsset.symbol, edge, obMode)) == false)
            {
                edge = edge.AddDays(-1);

                if (edge < getStartDateFor(pAsset))
                    return null;

            }

            return Utils.roundToDay(edge);
        }

        public static string pathFor(string pExchange, string pSymbol, DateTimeOffset pDate, string pType=obMode, string pRoot = Settings.STORAGE_FILE_LOCATION, string pPrefix= "glbx-mdp3-")
        {
            var sep = Path.DirectorySeparatorChar;

            //            return Cramos.get().mod<Storage>().getDataSetModificationDate(pRoot, pDate.ToString("yyyy-MM-dd") + "." + pType + ".csv.gz", pExchange + sep + pSymbol);

            return Cramos.get().mod<Storage>().getLocationFor(pRoot, (pPrefix ?? "")+pDate.ToString("yyyyMMdd") + "." + ( pType!=null ? pType+"." : "")+ "dbn.zst", pExchange + sep + pSymbol);
        }

        public static DbnFileReader unwrap(string pExchange, string pSymbol, DateTimeOffset pDate, string pType)
        {
            return unwrap(pathFor(pExchange, pSymbol, pDate, pType));
        } 

        public static DbnFileReader unwrap(string pPath)
        {
            if (System.IO.File.Exists(pPath) == false || Utils.GetFileSize(pPath) == 0)
                return null;

//            Log.debug("PUMP", "Unwrapping (" + pPath + ")");

            return (new DbnFileReader(pPath));
        }         
    }
}
