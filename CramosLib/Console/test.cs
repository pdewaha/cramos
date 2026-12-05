using Cramos.Framework.OrderBook;
using CsvHelper;
using CsvHelper.Expressions;
using DapperExtensions;
using Databento.Client.Builders;
using Databento.Client.Dbn;
using Databento.Client.Historical;
using Databento.Client.Models;
using MathNet.Numerics.Financial;
using MathNet.Numerics.Statistics;
using MemoryPack;
using MemoryPack.Compression;
using Microsoft.ML.Tokenizers;
using Microsoft.ML.Trainers;
using Microsoft.ML.Transforms.TimeSeries;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SharpLearning.Containers.Matrices;
using SharpLearning.CrossValidation.TrainingTestSplitters;
using SharpLearning.Metrics.Regression;
using SharpLearning.Optimization;
using SharpLearning.RandomForest.Learners;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Tensorboard;
using Tensorflow;
using static Cramos.Cramos;

namespace Cramos.Commands
{
    public class test : Command
    {

        async public Task<bool> zo()
        {
            var r = Cramos.get().db.get<Asset>(5212561721669782831);


            var b = Cramos.get().db.upsert(r);

            return true;
        }


            async public Task<bool> o()
        {
            var df = await DataFileHelper.fromDBN(new Asset(), "Z:\\storage\\cme\\M6E.FUT\\glbx-mdp3-20211230.statistics.dbn.zst");

            var mm = new MarketManager();

            foreach (var e in df.exus)
            {
                mm.Absorb(e);
            }

            Log.console("DONE with ("+df.exus.Count()+") items");

            mm.PrintAll(10);

            return true;
        }

        async public Task<bool> g()
        {

            for (int i = 0; i < 10; i++) {
                string filePath = "Z:\\storage\\cme\\M6E.FUT\\glbx-mdp3-20211230.statistics.dbn.zst";
                // 2. Initialize the file reader
                // It handles the underlying native file handle and DBN decoding
                using var reader = new DbnFileReader(filePath);

                // 3. Metadata is available immediately upon opening the file
                var metadata = reader.GetMetadata();

                Log.console($"Dataset: {metadata.Dataset}, Schema: {metadata.Schema}");

                // This map handles the resolution of IDs to Symbols across the file's time range
                var symbolMap = metadata.Symbols.ToList();
                var t = metadata.Mappings.ToList();


                Log.console("File Metadata:");
                Log.console($"  Version: {metadata.Version}");
                Log.console($"  Dataset: {metadata.Dataset}");
                Log.console($"  Schema: {metadata.Schema}");
                Log.console($"  Start: {metadata.Start} ({DateTimeOffset.FromUnixTimeMilliseconds(metadata.Start / 1_000_000):yyyy-MM-dd HH:mm:ss})");
                Log.console($"  End: {metadata.End} ({DateTimeOffset.FromUnixTimeMilliseconds(metadata.End / 1_000_000):yyyy-MM-dd HH:mm:ss})");
                Log.console($"  Limit: {metadata.Limit}");
                Log.console($"  Stype In: {metadata.StypeIn}");
                Log.console($"  Stype Out: {metadata.StypeOut}");
                Log.console($"  Ts Out: {metadata.TsOut}");
                Log.console($"  Symbol Cstr Len: {metadata.SymbolCstrLen}");
                Log.console($"  Symbol Count: {metadata.Symbols.Count}");

                Log.console($"  Symbols: {string.Join(", ", metadata.Symbols)}");
                // 4. Stream records from the file
                // This uses the same record-based streaming as the live/historical clients

                var tmp = new Dictionary<string, int>();

                await foreach (var record in reader.ReadRecordsAsync())
                {

                    if (record is InstrumentDefMessage dd)
                    {
                        var g = true;
                        // Re-use your existing strategy/analytics logic here
                        // mbo.Header.Timestamp is the original exchange nanosecond timestamp

                    }


                    // 5. Handle the MBO data
                    if (record is StatusMessage smsg)
                    {
                        Log.console(smsg.ToString());
                        // Re-use your existing strategy/analytics logic here
                        // mbo.Header.Timestamp is the original exchange nanosecond timestamp

                    }

                    // 5. Handle the MBO data
                    if (record is StatMessage statmsg)
                    {
                        Log.console(statmsg.ToString());
                        // Re-use your existing strategy/analytics logic here
                        // mbo.Header.Timestamp is the original exchange nanosecond timestamp

                    }


                    // 5. Handle the MBO data
                    if (record is MboMessage mbo)
                    {
                        var tmxp = true;
                        // Re-use your existing strategy/analytics logic here
                        // mbo.Header.Timestamp is the original exchange nanosecond timestamp

                    } else
                    {
                        var h = true;
                    }
                        var tt = record.GetType().Name;
                    if (tmp.ContainsKey(tt))
                        tmp[tt] += 1;
                    else
                        tmp[tt] = 1;

                }

                foreach (var k in tmp.Keys)
                    Log.console(k + "\t" + tmp[k]);

                Log.console("DONE");
            }
            return true;
        }
         

async public Task<bool> ml()
{
    // Create a random forest learner for classification with 100 trees
    var learner = new RegressionRandomForestLearner(trees: 100);

    var data = zigzag((int)(16001 / 84d), 84, 1, 10, 0);

    var observations = new F64Matrix(data.Count, 1);

    var targets = new double[observations.RowCount];

    var labels = new double[observations.RowCount];

    for (var i = 1; i < data.Count; i++)
        labels[i] = data[i] - data[i - 1];


    for (var i = 0; i < data.Count; i++)
    {
        if (i < data.Count)
        {
            if (i == 0 || i >= observations.RowCount)
                observations[i, 0] = 0;
            else
            if (data[i] > data[i - 1])
                observations[i, 0] = 1;
            else
            if (data[i] < data[i - 1])
                observations[i, 0] = -1;
        }
    }
    /*
    var trainer = new DTRegression(observations, labels, new string[] { "hint" });

    var result = trainer.start(null);

    trainer.dump();
    //Log.console("Error: " + result);


    /*
    var splitter = new NoShuffleTrainingTestIndexSplitter<double>(trainingPercentage: 0.25);

    var trainingTestSplit = splitter.SplitSet(observations, labels);
    var trainSet = trainingTestSplit.TrainingSet;
    var testSet = trainingTestSplit.TestSet;

    // learn the model
    var model = learner.Learn(observations, labels);

    var trainPredictions = model.Predict(trainSet.Observations);
    var testPredictions = model.Predict(testSet.Observations);

    // create the metric
    var metric = new MeanSquaredErrorRegressionMetric();

    // measure the error on training and test set.
    var trainError = metric.Error(trainSet.Targets, trainPredictions);
    var testError = metric.Error(testSet.Targets, testPredictions);
    */

    return true;
}
         
public static List<double> zigzag(int pPeriods, int pItemPerPeriod, double pBottom, double pTop, int pIntervalInMs)
{
    List<double> set = new List<double>();

    var delta = ((double)pTop - pBottom) / ((double)pItemPerPeriod / 2d);

    for (var i = 0; i < pPeriods; i++)
    {
        set.AddRange(linear(pItemPerPeriod / 2, pBottom, pTop, pIntervalInMs));
        set.AddRange(linear(pItemPerPeriod / 2, pTop, pBottom, pIntervalInMs));
    }

    return set;
}

public static List<double> linear(int pItems, double pFirstPrice, double pLastPrice, int pIntervalInMs)
{
    var set = new List<double>();

    var delta = ((double)pLastPrice - pFirstPrice) / (double)pItems;
    for (var j = 0; j < pItems; j++)
        set.Add((pFirstPrice + (j * delta)));

    return set;
}

async public Task<bool> bif()
{


    var t = Utils.isSubClass<MLModel>("TestMLModel");

    return true;

    await Cramos.get().mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.BBF).fetchAssets(Cramos.get().getAssets());

    var filepath = Cramos.get().mod<Storage>().getLocationFor("storage", "YFIUSDT" + Path.DirectorySeparatorChar + "2022-02-26.incremental_book_L2.csv.gz", "binance-futures");

    var b = Utils.isDBN(filepath, true);


    /*
    var filepath = Cramos.get().mod<Storage>().getLocationFor("storage", "ETHUSDT" + Path.DirectorySeparatorChar + "2022-07-19.derivative_ticker.csv.gz", "bybit");

    var a = Repo.unwrap<TardisCSVDerivativeTicker>(filepath);

    filepath = Cramos.get().mod<Storage>().getLocationFor("storage", "ETHUSDT" + Path.DirectorySeparatorChar + "2022-07-19.trades.csv.gz", "bybit");

    var b = TardisAPI.unwrap<TardisCSVTrades>(filepath);

    var sq = new SmartQueue();

    /*sq.Add(a);
    sq.Add(b);


    var sqc = sq.Count();
    */


    return true;

    /*    var result = Cramos.get().mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.BIF);
        var fetchedAssets = await result.fetchAssets(Cramos.get().getAssets());

        return true;*/
}


async public Task<bool> obt()
{


    var da = new DynamicArray();

    Log.console("Starting..");
    var len = 1000000000;

    using (var c1 = crono.start("SlowSetGet"))
    {
        for (var i = 0; i < len; i++)
        {
            da[i] = i;
        }

        for (var i = 0; i < len; i++)
        {
            if (da[i] != i)
                throw new Exception("Mismatch at index " + i);
        }

        Log.console(c1.getPrettyRuntime());
    }

    using (var c2 = crono.start("FastGetSet"))
    {
        var da2 = new double[len];
        for (var i = 0; i < len; i++)
        {
            da2[i] = i;
        }

        for (var i = 0; i < len; i++)
        {
            if (da2[i] != i)
                throw new Exception("Mismatch at index " + i);
        }
        Log.console(c2.getPrettyRuntime());
    }


    var pivot = len / 2;
    using (var c3 = crono.start("ResizeSet"))
    {
        var da3 = new ResizedArray();
        for (int i = 0, k = len / 2; i < len / 2; i++)
        {
            da3[pivot - i] = pivot - i;
            da3[pivot + i] = pivot + i;
        }

        for (var i = 0; i < len; i++)
        {
            if (da3[i] != i)
                throw new Exception("Mismatch at index " + i);
        }
        Log.console(c3.getPrettyRuntime());
    }

    Log.console("DONE");

    return true;


    //            var r = Repo.verifyIntegrity("Z:\\storage\\binance-futures\\RUNEUSDT\\2022-11-28.derivative_ticker.csv.gz", true);

    return true;
    Utils.isGZipped("Z:\\storage\\bybit-spot\\HOTUSDT\\2023-04-02.trades.csv.gz");

    var t = Utils.isGZipped("Z:\\storage\\bybit-spot\\HOTUSDT\\2023-04-02.trades.csv.gz");
    var tt = Utils.isGZipped("Z:\\tmp\\t");

    return true;
}


async public Task<bool> wr()
{

    if (new Syncher(this.cramos, Cramos.ENV.LAB).synch(false, false, false, true) == false)
        Log.console("Synch failed...");

    return true;

    /*    var t = new TestMLModel();
        t.policy = new AssetPolicy("DOTUSDT-BBF");
        t.parms = new Params();
        t.init();
        t.loadModels();
        var r = (t.classifiers.First().Value.trainer as ClassificationTrainer).predict(new double[] { 1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23});
        return true;


        ModelPackage.load(new TestMLModel(), Cramos.get().getAsset("DOTUSDT-BBF"), new double[0]);
    */

    return true;
    /*
    var mp = new ModelPackage()
    {
        id = 134314,
        accuracy = 1,
        asset = 123,
        featureimportance = "",
        parameters = new Params(),
        type = "TEST",
        version =14,
        parametrized = new double[0]
    };

    Cramos.get().db.upsert(mp);*/

    return true;
}

async public Task<bool> trainer()
{

    var tmp = File.ReadLines(this.cramos.mod<Storage>().getLocationFor("tmp", "heart_data.csv"));


    /*
    var fs = new FeatureSet()
    {
        dataset = new List<DataPoint>(),
        names = new string[] { "age", "gender", "height", "weight", "ap_hi", "ap_lo", "chol", "gluc", "smoke", "alco", "active" },                
    };

    var ls = new LabelSet(null)
    {
        data = new SortedList<long, Label>()
    };

    int i = 0;

    foreach (var data in tmp.Skip(1))
    {
        var features = data.Split(',').Skip(2).ToArray().Select(x=>double.Parse(x)).ToArray();
        var target = features.Last();
        features = features.SkipLast(1).ToArray();


        fs.dataset.add(new DataPoint() { Features = features });
        ls.data.Add(i++, new Label() { gain = target });

    }

    var trainer = new ClassificationTrainer(fs, ls, x=>x.gain);

    trainer.prepare();
    trainer.scan(getParameters(fs.names.Length), 500, (a, b) =>
    {
        Log.console("Progress " + a);
    });

    trainer.dump();
    */
    return true;
}
private IParameterSpec[] getParameters(int pParmCount)
{
    // minimumSplitSize, maxTreeDepth, featureSplit, subSampleRatio
    var parameters = new IParameterSpec[]
    {
                new MinMaxParameterSpec(min: 10, max: 250,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // trees

                new MinMaxParameterSpec(min: 1, max:  4,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // node split size

                new MinMaxParameterSpec(min: 100, max: 4000,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // maximumTreeDepth

                new MinMaxParameterSpec(min: 0, max: pParmCount,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Discrete), // featuresPrSplit

                new MinMaxParameterSpec(min: 0.5, max: 1,
                    transform: SharpLearning.Optimization.Transform.Linear, parameterType: ParameterType.Continuous), // subSampleRatio

    };

    return parameters;
}
async public Task<bool> bbb()
{/*

            var api = this.cramos.mod<Relay>().getAPI();
            var exc = this.cramos.mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.BBF);

            var result = await api.fetchCSV(exc, "DOTUSDT", new DateTimeOffset(2022, 5, 05, 0, 0, 0, TimeSpan.Zero), "trades", false);

            var ns = TardisAPI.unwrap<TardisCSVTrades>(result);
            */
    Log.console("DONE....");

    return true;
}

async public Task<bool> btc()
{
    var asset = this.cramos.getAsset("DOTUSDT-BBF");
    //var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, new DateTimeOffset(2022,5 , 05, 0, 0, 0, TimeSpan.Zero), Feed.ALL);
    //var snap1 = Cramos.get().mod<Storage>().getSnapshotFor(asset, new DateTimeOffset(2022, 3, 3, 0, 0, 0, TimeSpan.Zero));

    var bb = this.mod<AssetLoader>().loadAsset(ExchangeClient.EXCHANGE.BBF, "DOTUSDT", new DateTimeOffset(2022, 1, 20, 0, 0, 0, TimeSpan.Zero));

    return true;
}

async public Task<bool> aaa()
{
    var asset = this.cramos.getAsset("BTCUSDT-BBF");

    var p = new Pump(Cramos.get(), asset, new Compiler(Cramos.get(), asset, (a, b) => { }));


    await p.execute(Cramos.Now().AddDays(-10), 0);

    return true;
}

async public Task<bool> ind()
{

    var asks = new SortedDictionary<double, double>();
    var bids = new SortedDictionary<double, double>(Comparer<double>.Create(
        delegate (double x, double y)
        {
            return y.CompareTo(x);
        }
    ));


    asks.Add(1, 0);
    asks.Add(2, 0);
    asks.Add(3, 0);

    bids.Add(1, 0);
    bids.Add(2, 0);
    bids.Add(3, 0);

    return true;
}

async public Task<bool> chk()
{

    var dd = 1 / 9d;

    Log.console(dd + "");
    Log.console(Math.Round(dd, 3).ToString());

    return true;/*
            var asset = this.cramos.getAsset("DOTUSDT");
            //var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, new DateTimeOffset(2021, 12, 05, 0, 0, 0, TimeSpan.Zero), Feed.ALL);
            var snap1 = Cramos.get().mod<Storage>().getSnapshotFor(asset, new DateTimeOffset(2023, 1, 10, 0, 0, 0, TimeSpan.Zero));

            return true;*/
}
async public Task<bool> sf()
{
    var m = new Matrix(10);

    m.add("A", new string[] { "1", "2", "3" });
    m.add("B", new string[] { "1", "2" });

    m.add("A", new string[] { "4", "5", "6" });
    m.add("B", new string[] { "4", "5" });

    m.printVertical();

    return true;
}

async public Task<bool> sb()
{
    var asset = this.cramos.getAsset("DOTUSDT");
    var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, new DateTimeOffset(2021, 12, 05, 0, 0, 0, TimeSpan.Zero), Feed.ALL);

    var totalSet = datafile.exus.Where(x => x.isTrade).Take(1000).Select(x => x.price);
    var firstSet = totalSet.Take(500);
    var secondSet = totalSet.Skip(500).Take(500);

    var m = new Matrix(16);
    /*  var tt = Measures.from(totalSet);
      var m1 = Measures.from(firstSet);
      var m2 = Measures.from(secondSet);
      var f = m1.Merge(m2);*/
    /*
      tt.add(m, "Total");
      m1.add(m, "Set1");
      m2.add(m, "Set2");
      f.add(m, "Merged");
    */
    m.printVertical();


    return true;
 

    int len1, len2 = 0;
    Log.console("LEN1 " + len1 + " LEN2 " + len2);

    return true;
}

async public Task<bool> saas()
{
    var asset = this.cramos.getAsset("DOTUSDT-BBF");

    var p = new Pump(Cramos.get(), asset, new Compiler(Cramos.get(), asset, (a, b) => { }));


    var r = await p.execute(new DateTimeOffset(2022, 04, 01, 0, 0, 0, TimeSpan.Zero), 0);


    /*
    Log.console("RAW "+Pump.rawOB.Count()+" ITEMS SELL " + Pump.rawOB.Where(x => x.side == "ask").Count().R() + "  BUYS " + Pump.rawOB.Where(x => x.side == "bid").Count().R());

    Log.console("# " + Pump.cookedOB .Count()+" COOKED SELL " +Pump.cookedOB.Where(x=>Double.IsNaN(x.askSize)==false).Count().R()+" BUYS "+ Pump.cookedOB.Where(x => Double.IsNaN(x.bidSize) == false).Count().R());

    var aavg = Pump.obcs.Average(x => x.asks.Count());
    var bavg = Pump.obcs.Average(x => x.bids.Count());

    Log.console("OBCS "+Pump.obcs.Count()+" vs aavg "+aavg+" bavg "+bavg+" > 1 ask > 1 bid "+Pump.obcs.Where(x=>x.asks.Count()>0 || x.bids.Count()>0).Count());

    Log.console("More > 2 ask or bid side " + Pump.obcs.Where(x => x.asks.Count() > 2 || x.bids.Count() > 2).Count());

    Log.console("More < 2 ask or bid side " + Pump.obcs.Where(x => x.asks.Count() <= 2 && x.bids.Count() <= 2).Count());
    Log.console("More < 1 ask or bid side " + Pump.obcs.Where(x => x.asks.Count() <= 1&& x.bids.Count() <= 1).Count());


    Log.console("Raw over ("+ OBTools.over+") raw under ("+ OBTools.under+") with raw snap "+OBTools.snap);
    */

    return true;
}
async public Task<bool> saa()
{

    var asset = this.cramos.getAsset("DOTUSDT");
    var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, new DateTimeOffset(2021, 12, 05, 0, 0, 0, TimeSpan.Zero), Feed.ALL);

    DataFileTools.inspect(datafile);

    /*   
       int len1, len2;
       using (var compressor = new BrotliCompressor(1))
       {
           MemoryPackSerializer.Serialize(compressor, datafile.exus.Where(x=>x.type==EXU.TYPE.OBCHANGE));
           len1 = compressor.ToArray().Length;
       }

       var newExus = new List<EXU2>();

       foreach (var exu in datafile.exus.Where(x => x.type == EXU.TYPE.OBCHANGE))
       {
           var exu2 = new EXU2()
           {
               datetime = exu.datetime,
               asset = exu.asset,
               delay = exu.delay,
               type = exu.type,
           };

           var ed = new ExuData()
           {

           };

           if (exu.obcs != null && exu.obcs.asks.Count() > 1 || exu.obcs.bids.Count() > 1)
               ed.obcs = exu.obcs;
           else
           {
               if (exu.obcs.asks.Count() > 0)
               {
                   ed.askPrice = exu.obcs.asks[0].price;
                   ed.askSize = exu.obcs.asks[0].size;
               }

               if (exu.obcs.bids.Count() > 0)
               {
                   ed.bidPrice = exu.obcs.bids[0].price;
                   ed.bidSize = exu.obcs.bids[0].size;
               }

           }

           newExus.Add(exu2);
       }

       using (var compressor = new BrotliCompressor(1))
       {
           MemoryPackSerializer.Serialize(compressor, newExus);
           len2 = compressor.ToArray().Length;
       }


       Log.console("LEN1 " + len1 + " LEN2 " + len2);
       */
    return true;
}

async public Task<bool> sat()
{
    /*
    var tm = new TrendStrategy(new Params());

    var hash = tm.hash();
     tm = new TrendStrategy(new Params() { strategy = "TEST" });

    var hash2 = tm.hash();
    */
    return true;

    using (var c = crono.start("ReadRawPerf"))
    {
        LeecherEXUWriter.readRaw("Z:\\slogs\\DOTUSDT-BYBIT_2022_12_24.exus");
        Log.console("PERF " + c.getPrettyRuntime());
    }

    /*   var mem = Utils.getMemoryUsed(false);

       var result = MessagePack.MessagePackSerializer.Serialize(this.exus);

       using (var s = crono.start("SPEED1"))
       {
           MessagePack.MessagePackSerializer.Deserialize<List<STS>>(result);

           Log.console("TIME NEEDED with struct " + s.getRuntime().TotalMilliseconds + " mem " + ((Utils.getMemoryUsed(false) - mem) / 1000000) + " had len (" + result.Length + ") with items (" + this.exus.Count() + ")");
       }*/

    return true;
}

async public Task<bool> st()
{
    var asset = this.cramos.getAsset("DOTUSDT");
    var c = new Compiler(Cramos.get(), asset, (a, b) => { });

    await c.request(new DateTimeOffset(2022, 12, 06, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 12, 05, 0, 0, 0, TimeSpan.Zero), true);

    /*
    var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, new DateTimeOffset(2022, 12, 05, 0, 0, 0, TimeSpan.Zero), true);

    var sts = new SpeedTest();
    sts.test(datafile.exus);

    var distribution = datafile.exus.Where(x => x.type == SimpleEXU.TYPE.OBCHANGE).GroupBy(x => ((x as EXUOB).asks.Count() + (x as EXUOB).bids.Count()));

    foreach (var item in distribution)
        Log.console(item.Key + "\t" + item.Count());

    var snap = datafile.exus.Where(x => x.type == SimpleEXU.TYPE.OB_SNAPSHOT);
    var obc = datafile.exus.Where(x => x.type == SimpleEXU.TYPE.OBCHANGE);
    var dm = obc.DistinctBy(x => x.getArrivalTime()).Count();

    var d0 = obc.Count();
    var d1 = obc.Where(x => (x as EXUOB).asks.Count() > 1).Count();
    var d2 = obc.Where(x => (x as EXUOB).bids.Count() > 1).Count();

    var t = new EXUTrade();
    var s = new STS();

    if (t is iUpdate)
    {

    }
    */
    return true;
}

async public Task<bool> bu()
{
    var asset = this.cramos.getAsset("DOTUSDT");
    var c = new Compiler(Cramos.get(), asset, (a, b) => { });

    await c.request(new DateTimeOffset(2022, 12, 07, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 12, 05, 0, 0, 0, TimeSpan.Zero), true);

    return true;
}

async public Task<bool> coh()
{
    /*
    var asset = this.cramos.getAsset("DOTUSDT");


    using (var c = crono.start("LOADING"))
    {
        var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, new DateTimeOffset(2022, 12, 11, 0, 0, 0, TimeSpan.Zero), true);
        Log.console("LOADING TIME " + c.getRuntime().Milliseconds);

        byte[] bytes = null;
        byte[] bytes2 = null;
        using (var compressor = new BrotliCompressor(1))
        {

            List<SimpleEXU> simpleExus = new List<SimpleEXU>();

            var q = new Queue<EXU>(datafile.exus);
            var i = 0;
            while (q.Count > 0)
            {
                SimpleEXU simpleExu;

                if (q.Peek().type == EXU.TYPE.OBCHANGE || q.Peek().type == EXU.TYPE.OB_SNAPSHOT)
                    simpleExu = OBTools.collectBatch2(q);
                else
                {
                    var exu = q.Dequeue();
                    simpleExu = exu.ToSimpleEXU();
                }

                simpleExus.Add(simpleExu);

                i++;
            }

            Log.console("Collected count is " + simpleExus.Count()+" vs orig " + datafile.exus.Count());

            var df2 = new DataFile2()
            {
                exus = simpleExus.ToArray(),
            }; 

            MemoryPackSerializer.Serialize(compressor, df2);
            bytes = compressor.ToArray();

            File.WriteAllBytes("z:\\tmp\\test", bytes);

        }

        bytes2 = File.ReadAllBytes("z:\\tmp\\test");
        using (var cc = crono.start("LOADINGM_EMORY"))
        {


            var decompressor = new BrotliDecompressor();

            // Get decompressed ReadOnlySequence<byte> from ReadOnlySpan<byte> or ReadOnlySequence<byte>
            var decompressedBuffer = decompressor.Decompress(bytes2);
            var value = MemoryPackSerializer.Deserialize<DataFile2>(decompressedBuffer);


            //                        MemoryPackSerializer.Deserialize<DataFile>(bytes2);
            Log.console("LOADING TIME  2     <<" + cc.getRuntime().Milliseconds);

            return true;
            EXU[] arr = new EXU[value.exus.Count()];

            for (var i = 0; i < 12000; i++)
                arr[i] = new EXU();

            using (var ccc = crono.start("LOADING_MEMORY_BOXING"))
            {


                for (var i = 0; i< value.exus.Count();i++)
                {

                    arr[i % 12000] = new EXU();
                    arr[i % 12000].id = value.exus[i].id;
                    arr[i % 12000].size = value.exus[i].size.Value;
                    arr[i % 12000].price = value.exus[i].price.Value;
                    arr[i % 12000].type = value.exus[i].type;
                    arr[i % 12000].side = value.exus[i].side;
                    arr[i % 12000].datetime = value.exus[i].datetime;
                    arr[i % 12000].delay = value.exus[i].delay;
                    //arr[i % 12000]. = value.exus[i].obcs;
                }                      

                Log.console("LOADING TIME  boxing    <<" + ccc.getRuntime().Milliseconds);
            }
        }


        Log.console("DONE");
    }
    /*
    using (var c = crono.start("LOAD2ING"))
    {
        var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, new DateTimeOffset(2022, 12, 11, 0, 0, 0, TimeSpan.Zero), true);

        byte[] bytes = null;
        byte[] bytes2 = null;
        using (var compressor = new BrotliCompressor())
        {

            var df2 = new DataFile2()
            {
                exus = new SimpleEXU[datafile.exus.Count()],
            };

            for (var i = 0; i < datafile.exus.Count(); i++)
            {
                df2.exus[i].id = datafile.exus[i].id;
                df2.exus[i].size = datafile.exus[i].size;
                df2.exus[i].price = datafile.exus[i].price;
            }

            bytes = MessagePack.MessagePackSerializer.Serialize<DataFile2>(df2);

            File.WriteAllBytes("z:\\tmp\\test2", bytes);

            bytes2 = File.ReadAllBytes("z:\\tmp\\test2");

        }

        using (var cc = crono.start("LOADINGM2_EMORY"))
        {

            var result = MessagePack.MessagePackSerializer.Deserialize<DataFile2>(bytes2);



            //                        MemoryPackSerializer.Deserialize<DataFile>(bytes2);
            Log.console("LOADING TIME  XXXX " + cc.getRuntime().Milliseconds);

        }




        Log.console("DONE");
    }
    */

    return true;

}

async public Task<bool> oo()
{
    var result = this.cramos.getAsset("DOTUSDT").getExchangeClient().getOpenOrders("DOTUSDT");

    return true;
}

async public Task<bool> upa()
{
    Log.console(Utils.Unpack(-2639895735573870268));
    this.cramos.getAsset("DOTUSDT").getHash();
    return true;
}

async public Task<bool> save()
{

    var asset = this.mod<AssetLoader>().loadAsset(ExchangeClient.EXCHANGE.BBF, "FTMUSDT");

    asset.updated = Cramos.RealNow();
    this.cramos.db.save(asset);

    return true;
}


async public Task<bool> bin()
{
    var result = LeecherEXUWriter.readRaw(this.mod<Storage>().getLocationFor("slogs", "BTCUSDT-BYBIT_2022_12_23.exus"));

    var halt = true;

    return true;
}

async public Task<bool> stream()
{

    //            var result = this.mod<AssetLoader>().loadAssets(this.cramos.getAssets().getUsingPolicy("DOTUSDT"), true);

    return true;
}


public class con
{
    public List<EXU> l;
}
         

async public Task<bool> sy()
{

    var asset = this.mod<AssetLoader>().loadAsset(ExchangeClient.EXCHANGE.BBF, "FTMUSDT");

    this.mod<AssetLoader>().synchUp(asset);


    return true;

}

async public Task<bool> sts()
{

    this.cramos.mod<Relay>().startStream(this.cramos.getAssets());


    return true;

} 

async public Task<bool> sup()
{
    var asset = this.mod<AssetLoader>().loadAsset(ExchangeClient.EXCHANGE.BBF, "DOTUSDT");

    this.mod<AssetLoader>().synchUp(asset);

    return true;
}

async public Task<bool> load()
{
            var asset = this.mod<AssetLoader>().loadAsset(ExchangeClient.EXCHANGE.CME, "M6E.FUT", new DateTimeOffset(2025, 3, 10, 0, 0, 0, TimeSpan.Zero));
            asset.instrumentMng.stitched.daily.dump();
            asset.instrumentMng.stitched.daily.dumpMetrics();
            var t = asset.instrumentMng.stitched.daily;

         /*  for (int i = 0; i < 28; i++)
            {
                Log.console(" DAY: -"+i+"  HOURS: " + t.Skip(i).First().get(MicroMetric.ID.SESSIONPROGRESS).Maximum);
            }
         */

            //    Log.console("CHECK ON INSTRUMENT " + asset.instrumentMng._activeInstrument);
            // asset.instrumentMng.active.check();

            //  var snap1 = Cramos.get().mod<Storage>().getSnapshotFor(asset, new DateTimeOffset(2025, 1, 6, 0, 0, 0, TimeSpan.Zero));


            //var df = Cramos.get().mod<Storage>().getDataFileFor(asset, new DateTimeOffset(2022, 12, 12, 0, 0, 0, TimeSpan.Zero), Feed.ALL);

            //            var snap1bin = JsonConvert.SerializeObject(snap1);  

            /*       var snap2 = Cramos.get().mod<Storage>().getSnapshotFor(asset, new DateTimeOffset(2022, 04, 30, 0, 0, 0, TimeSpan.Zero));
                   var co = snap1.candles[15].Count();*/

            //          var snap2bin = JsonConvert.SerializeObject(snap2);

            return true;
}

         

         

/*
async public Task<bool> bb()
{

    var asset= this.mod<AssetLoader>().loadAsset((int)ExchangeClient.EXCHANGE.BYBIT, "FTMUSDT", new DateTimeOffset(2022, 11, 10, 0, 0, 0, TimeSpan.Zero));
    Cramos.get().mod<Computer>().touchCandles(asset, Settings.COMPUTER_VERSION, false);

    //var c = new Compiler(this.cramos, this.cramos.getAsset("FTMUSDT"));
    //c.test(new DateTimeOffset(2022, 11, 10, 0, 0, 0, TimeSpan.Zero));

    return true;
}*/


async public Task<bool> ll()
{


    var asset = this.mod<AssetLoader>().loadAsset(ExchangeClient.EXCHANGE.BBF, "FTMUSDT", new DateTimeOffset(2022, 3, 16, 0, 0, 0, TimeSpan.Zero));


    return true;
}

async public Task<bool> nw()
{/*
            var api = this.cramos.mod<Relay>().getAPI();
            var exc = this.cramos.mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.BBF);

            var result = await api.fetchCSV(exc, "FTMUSDT", Cramos.RealNow(), "trades", false);

            var ns = TardisAPI.unwrap<TardisCSVTrades>(result);

            return true;

            var c = new Compiler(this.cramos, this.cramos.getAsset("FTMUSDT"));
            c.request(new DateTimeOffset(2022, 11, 21, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 11, 10, 0, 0, 0, TimeSpan.Zero), true);
            */
    return true;
}

async public Task<bool> tp()
{

    Cramos.get().setMute(false);
    var c = new Compiler(this.cramos, this.cramos.getAsset("FTMUSDT"));
    await c.request(new DateTimeOffset(2022, 11, 27, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 11, 20, 0, 0, 0, TimeSpan.Zero), false);

    Log.console("Finished TP");

    return true;
}


async public Task<bool> y()
{


    return true;
}
/*
async public Task<bool> aa()
{
    // var result = await this.cramos.mod<AssetLoader>().loadCandles(new List<Asset>() { this.cramos.getAsset("FTMUSDT")}, Cramos.RealNow().AddDays(-2));

    var messages = await this.cramos.mod<Relay>().getAPI().fetch(new List<Asset>() { this.cramos.getAsset("FTMUSDT") }, TardisUrlBuilder.OPTIONS.EMPTY, Utils.roundToDay(Cramos.RealNow().AddDays(-2)), Cramos.RealNow(), new List<string>() { "trade_bar_3600s" });

    var output = messages.Select(x => (x.OpenTimestamp.ms(), x.CloseTimestamp.ms(), x.Volume));
    var candle = new Candle();

    return true;
}*/



async public Task<bool> qq()
{
    var result = await this.cramos.mod<Relay>().getAPI().getExchangeMetaData("bybit");

    return true;
}
/*

async public Task<bool> x()
{
    var result = await this.cramos.mod<Relay>().getAPI().getHistoryDepth(this.cramos.getAsset("FTMUSDT"));

    return true;
}

*/
async public Task<bool> c()
{/*
            var assets = this.cramos.getAssets().getSelected(true, true, true);

            using (var c = crono.start("Loading"))
            {
                await this.cramos.mod<AssetLoader>().loadCandles(assets, new DateTimeOffset(2022, 11, 13, 0, 0, 0, 0, TimeSpan.Zero));
                Log.console(c.getPrettyRuntime());
            }
            */

    return true;
}
         

async public Task<bool> close()
{

    // Cramos.get().mod<Tardis>().close();

    return true;
}


async public Task<bool> text()
{
    for (var i = 0; i < 25; i++)
        Konsole.info("Text Text Text");

    return true;
}

async public Task<bool> success()
{
    Log.info("TEST", "Success");

    return true;
}

async public Task<bool> fail()
{
    Log.info("TEST", "Fail");

    return false;
}


async public Task<bool> log()
{
    Log.debug("TEST", "DEBUG log entry");
    Log.info("TEST", "INFO log entry");
    Log.warning("TEST", "WARN log entry");
    Log.error("TEST", "ERROR log entry");

    return true;
}
         

async public Task<bool> symbols()
{
    var ftx = this.cramos.mod<Exchanges>().getExchanges().First().Value;
    //     var ra = await (ftx as FTXExchangeClient).symbols(null);

    var halt = true;

    return true;
}

async public Task<bool> writer()
{

    var file = this.cramos.mod<FileHistorizer>().addDatasets("fundamentals");
    /*
     for (var i = 0; i < 10; i++)
     {
         file.write(new Trade { asset = i, price=i });
         await Task.Delay(1500);
     }
    */
    return true;
}


async public Task<bool> mail()
{
    return Utils.sendMail(this.cramos.config.TargetMail ?? "test@example.com", "Testing", "Test message body");
}

async public Task<bool> heartbeat(string pP = "1")
{
    if (pP == "1")
    {
        Bus.notify(new HeartbeatUpdate(int.Parse(pP), new long[] { this.cramos.getAssets().get("ICP-PERP").id }, "TestStrategy"));
    }


    if (pP == "2")
    {
        Bus.notify(new HeartbeatUpdate(int.Parse(pP), new long[] { this.cramos.getAssets().get("ADA-PERP").id }, "TestBot"));
    }

    return true;
}


async public Task<bool> parms()
{
    var p = new Params();

    var workers = p.workers;
    p.workers = 5;
    var t = p.workers;


    //     var d = p.cloneAndMerge(new Params() { maxDrawDown=999});

    return false;
}


async public Task<bool> realnow()
{
    Log.info("TEST", "Regle " + Utils.roundToDay(Cramos.RealNow()).AddDays(-1));
    return false;
}
async public Task<bool> plans()
{

    var b1 = Benchmark.spawn(new Params() { workitems = new string[] { "A" }, count = 25 });
    var b2 = Benchmark.spawn(new Params() { workitems = new string[] { "A" }, count = 25 });

    b1.start(b2);

    return true;
}

async public Task<bool> logs()
{
    await log();
    return true;
}

public async Task<bool> import()
{
    return true;

}
public async Task<bool> indi()
{
    /*
    var features = this.cramos.getAsset("ICP-PERP").features;
    var indi = new Indicators();
    //features.setMode(AssetFeatures.MODE.FULL_SCAN); 

    //i.AccuDistLine(14,)
    using (var c = crono.start("13Million"))
    {
        indi.AccuDistLine(14, Candles.RES.I_15s);
        c.stopAndLog(true);
    }

    using (var c = crono.start("13MillionSingle"))
    {

        var size = features.asset.history.candles[(int)Candles.RES.I_15s].Count();
        for (var i = 14; i < size;i++)
            indi.AccuDistLine(14, Candles.RES.I_15s);

        c.stopAndLog(true);
    }
    */
    return true;
}

public async Task<bool> computer()
{

    this.cramos.getAssets().getUsingPolicy("ICP*").preloadAssets(true, true);
    //this.cramos.getAssets().loadAssets(Cramos.RealNow(), false);
    var asset = this.cramos.getAsset("ICP-PERP");
    asset.load(Cramos.RealNow().AddDays(-1));

    asset.checkForCompleteness(true);

    /*      var trade = new TradeUpdate(Cramos.RealNow(), asset.id, 11, 1, true, asset.history.datapoints[0].id + 10);

          asset.update(trade);
    */
    //     this.mod<Computer>().compute(asset, null, true, null, true);

    return true;
}

/*
async public Task<bool> pack()
{
    try
    {

        var file = @"Z:\storage\BTC-PERP\20211228.TradeSource";

        this.Assert(File.Exists(file) == null, "File doesn't exist");


        var data = JsonExtensions.DeserializeFromFileCompressed<DataFile>(file);

        this.Assert(data == null, "Source corrupted");

        Utils.writeFile(file + Settings.PACK_FILE_EXTENSION, MessagePackSerializer.Serialize(data));

        Log.console("All good for pack, checking unpack");


        var datafile = MessagePackSerializer.Deserialize<DataFile>(Utils.readFile(file + Settings.PACK_FILE_EXTENSION));

        this.Assert(datafile == null, "Deserialize corrupted");

        Log.console("All good for json");
    }
    catch (Exception ex)
    {
        Log.error("CONSOLE", "Error (" + ex.Message + ")", ex);
    }

    return true;

}
*/
async public Task<bool> unpack(string pCount = "1")
{/*
            var file = this.cramos.getOptions().folder + "/BTC-PERP/20211228.TradeSource" + Settings.PACK_FILE_EXTENSION;
            file = @"Z:\storage\BTC-PERP\20211228.TradeSource" + Settings.PACK_FILE_EXTENSION;

            this.Assert(File.Exists(file) == null, "File doesn't exist");

            var c = crono.start("PACK");

            for (var i = 0; i < int.Parse(pCount); i++)
            {

                var data = MessagePackSeria lizer.Deserialize<DataFile>(Utils.readFile(file));
                this.Assert(data == null, "Invalid dataformat");

            }


            Log.console("All good for pack");

            c.stopAndLog();

            c = crono.start("JSON");

            file = this.cramos.getOptions().folder + "/BTC-PERP/20210426.TradeSource";


            this.Assert(File.Exists(file) == null, "File doesn't exist");

            for (var i = 0; i < int.Parse(pCount); i++)
            {

                this.Assert(JsonExtensions.DeserializeFromFileCompressed<DataFile>(file) == null, "Invalid dataformat");

            }


            Log.console("All good for json");

            c.stopAndLog();
            */
    return true;
}

async public Task<bool> q(string pN)
{
    await Task.Run(() => Bus.notify(new TestUpdate(pN, 8000)));

    return true;
}

async public Task<bool> trace()
{
    Log.trace("TEST", "Testing trace!");
    return true;
}

async public Task<bool> dbreset()
{

    this.mod<DBMS>().reset((x) =>
    {
        Log.info("DB", "Resting a DB connection to (SimulatedDB)");
        return new SimulatedDB(this.cramos, true, x);
    });

    return true;
}
/*
async public Task<bool> staging()
{

    var trades = new TradeUpdate[] { new TradeUpdate(Cramos.RealNow().AddDays(-1), 1, 1, 1, true, 3149241169), new TradeUpdate(Cramos.RealNow().AddDays(-1), 1, 1, 1, true, 3149247203) };
    trades[0].computed = new double?[] { 1,2,3};
    trades[1].computed = new double?[] { 4, 5, 6 };

    var stage = this.cramos.mod<ETL>().powerWriteTrades(new List<TradeUpdate>(trades), false);
    //stage.execute(Cramos.RealNow().AddDays(-1), trades);

    return true;
}*/


async public Task<bool> order()
{
    //  Bus.notify(new OrderUpdate(1, Cramos.Now(), ExchangeOrder.STATE.NEW, 1, 1, -3452921450186419379, ""));
    return true;
}

async public Task<bool> storage()
{
    Log.console("Testing storage");

    return true;
}

async public Task<bool> cc()
{
    var asset = this.cramos.getAssets().get("BTC-PERP");
    //       broker.closePosition(asset, asset.position);
    return true;
}
async public Task<bool> san()
{
    var san = new SanAPI();

    await san.get(new Asset() { coin = "BTC", symbol = "BTC-PERP", slug = "bitcoin" }, Utils.roundToDay(Cramos.RealNow()).AddDays(-2), Utils.roundToDay(Cramos.RealNow()).AddDays(-1));
    return true;

}

async public Task<bool> exception()
{

    Log.error("TEST", "Payload", new Exception());
    return true;
}
    }
}