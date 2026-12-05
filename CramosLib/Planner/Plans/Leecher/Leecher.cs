using CryptoExchange.Net.CommonObjects;
using CsvHelper;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.FSharp.Core.CompilerServices;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers.FastTree;
using Microsoft.VisualBasic;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Diagnostics.SymbolStore;
using System.Dynamic;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.WebSockets;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Schema;
using Tensorflow;
using Tensorflow.Operations.Activation;
using static Cramos.Commands.test;
using static Google.Protobuf.Reflection.SourceCodeInfo.Types;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Cramos.Framework.Planner.Plans.Leecher
{
    public class Leecher : Plan
    {

        public static string TAG = typeof(Leecher).Name;
        public const int DATASET_DEPRECATION_IN_DAYS = 14;

        public static bool ONLY_RUN_CSV_ON_PROD = true;


        private GenericBlockDecoupler<TardisMessage> decoupler;
        private TardisCSVParser csvParser;
        private TardisParser exuParser;
        private Dictionary<string, TardisRawWebsocket> sockets;

        private TardisRawWebsocket socket;
        private List<RawAsset> assets;
        private SemaphoreSlim semaphore;
        private Queue<TardisCSVEntry> csvBuffer;
        private Queue<EXU> exuBuffer;

        private bool csvEnabled;

        public override Run spawnRun()
        {
            var run = base.spawnRun();

            if (run == null)
                throw new Fail("Base Spawn fail");

            var items = popWorkItems();

            return Run.spawn(this, items.ToArray(), new Params()
            {
                label = "Leecher(" + string.Join(',', items) + ")",
                start = Utils.roundToDay(Cramos.RealNow()),
            });
        }


        async public override Task<bool> executeRun(Run pRun)
        {
            if (await base.executeRun(pRun) == false)
                return false;

            Log.trace("Leecher", "Leecher ready for (" + run.workitems.limit(999) + ")");

            csvEnabled = Cramos.get().isProd() || ONLY_RUN_CSV_ON_PROD == false;
            csvParser = new TardisCSVParser();
            exuParser = new TardisParser();
            decoupler = new GenericBlockDecoupler<TardisMessage>(cramos, parse, cramos.config.commitInterval);
            sockets = new Dictionary<string, TardisRawWebsocket>();
            assets = new List<RawAsset>();
            semaphore = new SemaphoreSlim(1);
            csvBuffer = new Queue<TardisCSVEntry>();
            exuBuffer = new Queue<EXU>();

            mod<Cron>().add(Cron.INTERVAL.FifteenMinutes, LeecherCSVWriter.compress, "LeecherCompressor");
            mod<Cron>().add(Cron.INTERVAL.FifteenMinutes, LeecherEXUWriter.cleanUp, "StreamLogCleaner");


            await Cramos.get().getAssets().preloadAssets(false, false);

            var realAssets = Cramos.get().getAssets().getSelected();

            Log.info("LEECHER", "Loaded (" + realAssets.Count + ") real assets");

            decoupler.start(); 

            var symbols = await getSymbols(realAssets);


            Log.info("LEECHER", "Leecher aiming at ("+symbols.Count+") symbols"); 
            foreach (var exchange in symbols.Select(x => x.exchange).Distinct())
                sockets.Add(exchange, new TardisRawWebsocket(cramos.config.tardisEndpoint, cramos.config.tardisDevAPIKey));

            foreach (var socket in sockets)
            {
                new Thread(() =>
                {
                    Log.debug("LEECHER", "Spawning socket for ("+ socket.Key + ")");
                    var candidates = symbols.Where(x => (x.exchange == socket.Key)).ToList();
                    socket.Value.start(socket.Key, candidates, x => decoupler.enqueue(x), null, null);
                    assets.AddRange(candidates);
                }).Start();
            }

            return true;
        }

        async private Task<List<RawAsset>> getSymbols(List<Asset> pSelected)
        {
            var dm = new DataSetManager();

            Log.console("Calculating pairs, hold on");

            var pairs = dm.getPairs();
            var allowedIDs = pSelected.Where(x=>x.rawAsset!=null).Select(x=>x.rawAsset.id).ToList();

            Log.console("Found (" + pairs.Count() + ") valid pairs");

            var result = new List<RawAsset>();

            foreach (var pair in pairs)
                if (allowedIDs.Contains(pair.id) && pair.historisation)
                    result.add(pair);


            if (result.Count == 0)
                Log.warning("LEECHER", "No pairs to historize found");

            return result;
        } 


        async public override Task<string> getDescription()
        {
            if (run == null)
                return "Leecher";

            return "Leecher (" + run.workitems.Count() + "#), (" + run.workitems.limit(25) + "), logged (" + run.datapoints + ")  ";
        }

        private void spawnExchangeDisconnect(TardisMessage pMsg)
        {
            foreach (var item in this.assets.Where(x => x.exchange == pMsg.Exchange))
            {
                if (this.csvEnabled)
                {
                    csvBuffer.Enqueue(new TardisCSVDisconnect()
                    {
                        exchange = pMsg.Exchange,
                        symbol = item.symbol,
                        local_timestamp = pMsg.LocalTimestamp.ToUnixTimeMicroseconds(),
                        timestamp = pMsg.LocalTimestamp.ToUnixTimeMicroseconds()
                    });
                }
                pMsg.Symbol = item.symbol;
                var exus = this.exuParser.parse(pMsg, 0);
                if (exus != null && exus.Count() == 1)
                    exuBuffer.Enqueue(exus.First());
            }
        }

        // { "liquidation", "derivative_ticker", "quote", "bookTicker", "trade", "book_change" };
        public void parse(List<TardisMessage> pMesg)
        {

            run.datapoints += pMesg.Count;
            run.progress = 1;

            foreach (var msg in pMesg)
            {
                if (msg.Type == "disconnect")
                {
                    this.spawnExchangeDisconnect(msg);
                    continue;
                }

                var exus = exuParser.parse(msg, 0);
                if (exus != null)
                {
                    foreach (var item in exus)
                        if (item != null)
                            exuBuffer.Enqueue(item);
                }

                if (csvEnabled)
                {
                    var entry = csvParser.parse(msg);

                    if (entry != null)
                    {
                        foreach (var item in entry)
                            if (item != null)
                                csvBuffer.Enqueue(item);
                    }
                }
            }

            if ((csvBuffer.Count + exuBuffer.Count) == 0)
                return;

            semaphore.Wait();

            try
            {
                new Thread(() =>
                {
                    try
                    {
                        LeecherCSVWriter.commit(csvBuffer.DequeueAvailable());
                        LeecherEXUWriter.commit(exuBuffer.DequeueAvailable());
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }).Start();

            }
            catch (Exception e)
            {
                semaphore.Release();
            }
        }

        public static Plan spawn(Params pParams = null)
        {
            return spawn<Leecher>(pParams.cloneAndMerge(new Params() { logging = true/*, workitems = new string[] { "*" } */}), "Leecher");
        }
    }
}
