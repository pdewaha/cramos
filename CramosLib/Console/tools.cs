using Dapper;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class tools : Command
    {

      
        public void main(string pEnabled)
        {
            this.cramos.setMute(pEnabled.matchYes());
        }
        async public Task<bool> datasets()
        {
            var dm = new DataSetManager();
            
            foreach (var item in dm.getPairs())
            {
                Log.console("PAIR: " + item.symbol + "@" + item.exchange + " " + item.type);
            }

            return true;
        }


        async public Task<bool> pnl()
        {

            var asset = this.cramos.getAsset("ICP-PERP");

            asset.position = new Position(asset);

            var buy = 0;
            var sell = 1;
            /*
            testpnl(asset, 1, 10, buy);            
            testpnl(asset, 1.1m, 10, sell);

            Log.console("##################################");

            testpnl(asset, 1, 10, sell);
            testpnl(asset, 0.9m, 10, buy);

            Log.console("##################################");

            testpnl(asset, 1, 10, sell);
            testpnl(asset, 1.5m, 10, buy);

            Log.console("##################################");
            Log.console("##################################");*/

            testpnl(asset, 1, 10, buy);
            testpnl(asset, 1, 20, sell);
        //    testpnl(asset, 1, 10, buy);

            return true;
        }

        private void testpnl(Asset asset, decimal price, decimal size, int side)
        {
            /*var u = new OrderUpdate() { averageprice = price, filledsize = size, side = side};
            var result = this.cramos.mod<Broker>().sliceRecalcuation(asset, u);
            
            if (result != null)
            {
                Log.console("Have pnl ("+result.ToString()+")");
            }*/

        }




        async public Task<bool> bench()
        {
            /*
            var pa = MessagePackSerializer.Serialize(new BroadcastUpdate() { message= "TEST" });

            var da = MessagePackSerializer.Deserialize<BroadcastUpdate>(pa);


            return true;
            var payload ="{\"trade\":{\"ID\":4419706076,\"id\":4419706076,\"asset\":-3422578227794685107,\"price\":5.3,\"size\":0.57,\"datetime\":\"2022-07-01T21:11:12.743285+00:00\",\"metrics\":[1.0,1.0,0.0,0.0,0.0],\"computed\":[0.0,0.0],\"orderbook\":{\"asks\":[{\"Item1\":5.31,\"Item2\":6386.56},{\"Item1\":5.32,\"Item2\":19795.12},{\"Item1\":5.33,\"Item2\":1505.8},{\"Item1\":5.34,\"Item2\":45892.7},{\"Item1\":5.35,\"Item2\":19218.1},{\"Item1\":5.36,\"Item2\":1933.57},{\"Item1\":5.37,\"Item2\":7048.87},{\"Item1\":5.38,\"Item2\":5025.44},{\"Item1\":5.39,\"Item2\":8728.69},{\"Item1\":5.4,\"Item2\":4779.01},{\"Item1\":5.41,\"Item2\":913.83},{\"Item1\":5.42,\"Item2\":4574.05},{\"Item1\":5.43,\"Item2\":659.65},{\"Item1\":5.44,\"Item2\":4610.1},{\"Item1\":5.45,\"Item2\":539.09},{\"Item1\":5.3,\"Item2\":0.57},{\"Item1\":5.47,\"Item2\":0.63},{\"Item1\":5.49,\"Item2\":4.92},{\"Item1\":5.5,\"Item2\":4760.85},{\"Item1\":5.51,\"Item2\":247.97},{\"Item1\":5.52,\"Item2\":145.09},{\"Item1\":5.54,\"Item2\":65.54},{\"Item1\":5.55,\"Item2\":4515.64},{\"Item1\":5.56,\"Item2\":1103.02},{\"Item1\":5.58,\"Item2\":1104.6},{\"Item1\":5.59,\"Item2\":1336.53},{\"Item1\":5.6,\"Item2\":3006.89},{\"Item1\":5.61,\"Item2\":142.79},{\"Item1\":5.62,\"Item2\":39.53},{\"Item1\":5.64,\"Item2\":20.0},{\"Item1\":5.65,\"Item2\":300.0},{\"Item1\":5.66,\"Item2\":141.51},{\"Item1\":5.67,\"Item2\":1.2},{\"Item1\":5.7,\"Item2\":1754.38},{\"Item1\":5.71,\"Item2\":10.16},{\"Item1\":5.72,\"Item2\":3.59},{\"Item1\":5.74,\"Item2\":1036.28},{\"Item1\":5.75,\"Item2\":2625.11},{\"Item1\":5.77,\"Item2\":10.06},{\"Item1\":5.78,\"Item2\":200.22},{\"Item1\":5.8,\"Item2\":3099.57},{\"Item1\":5.82,\"Item2\":9.97},{\"Item1\":5.83,\"Item2\":3.59},{\"Item1\":5.84,\"Item2\":137.03},{\"Item1\":5.88,\"Item2\":9.87},{\"Item1\":5.9,\"Item2\":1694.91},{\"Item1\":5.92,\"Item2\":2033.51},{\"Item1\":5.94,\"Item2\":1832.74},{\"Item1\":5.96,\"Item2\":1865.67},{\"Item1\":5.99,\"Item2\":2.0},{\"Item1\":6.0,\"Item2\":3333.33},{\"Item1\":6.04,\"Item2\":3.59},{\"Item1\":6.05,\"Item2\":152.94},{\"Item1\":6.1,\"Item2\":100.0},{\"Item1\":6.12,\"Item2\":100.0},{\"Item1\":6.15,\"Item2\":100.0},{\"Item1\":6.21,\"Item2\":259.79},{\"Item1\":6.25,\"Item2\":3.59},{\"Item1\":6.33,\"Item2\":8541.31},{\"Item1\":6.4,\"Item2\":360.33},{\"Item1\":6.42,\"Item2\":4002.0},{\"Item1\":6.47,\"Item2\":31.55},{\"Item1\":6.5,\"Item2\":100.0},{\"Item1\":6.52,\"Item2\":100.0},{\"Item1\":6.58,\"Item2\":2.68},{\"Item1\":6.6,\"Item2\":204.0},{\"Item1\":6.64,\"Item2\":2.0},{\"Item1\":6.65,\"Item2\":130.0},{\"Item1\":6.75,\"Item2\":11.08},{\"Item1\":6.76,\"Item2\":236.87},{\"Item1\":6.77,\"Item2\":119.48},{\"Item1\":6.78,\"Item2\":300.0},{\"Item1\":6.8,\"Item2\":200.0},{\"Item1\":6.86,\"Item2\":2.0},{\"Item1\":6.97,\"Item2\":22.0},{\"Item1\":7.0,\"Item2\":285.71},{\"Item1\":7.01,\"Item2\":7012.74},{\"Item1\":7.07,\"Item2\":2.0},{\"Item1\":7.17,\"Item2\":20.58},{\"Item1\":7.21,\"Item2\":81.97},{\"Item1\":7.29,\"Item2\":2.0},{\"Item1\":7.43,\"Item2\":3386.68},{\"Item1\":7.5,\"Item2\":281.12},{\"Item1\":7.52,\"Item2\":7810.35},{\"Item1\":7.67,\"Item2\":208.62},{\"Item1\":7.86,\"Item2\":1000.0},{\"Item1\":8.0,\"Item2\":135.37},{\"Item1\":8.2,\"Item2\":100.0},{\"Item1\":8.32,\"Item2\":130.18},{\"Item1\":8.4,\"Item2\":13349.24},{\"Item1\":8.46,\"Item2\":367.0},{\"Item1\":8.53,\"Item2\":117.23},{\"Item1\":8.65,\"Item2\":24.55},{\"Item1\":8.7,\"Item2\":11.08},{\"Item1\":9.0,\"Item2\":4.0},{\"Item1\":9.1,\"Item2\":1000.0},{\"Item1\":9.37,\"Item2\":20.96},{\"Item1\":9.44,\"Item2\":11.55},{\"Item1\":9.45,\"Item2\":20.96},{\"Item1\":5.46,\"Item2\":129.44}],\"bids\":[{\"Item1\":1.78,\"Item2\":0.56},{\"Item1\":5.29,\"Item2\":12039.07},{\"Item1\":5.28,\"Item2\":13323.24},{\"Item1\":5.27,\"Item2\":1315.05},{\"Item1\":5.26,\"Item2\":47417.0},{\"Item1\":5.25,\"Item2\":938.66},{\"Item1\":5.24,\"Item2\":20322.77},{\"Item1\":5.23,\"Item2\":11439.64},{\"Item1\":5.22,\"Item2\":605.26},{\"Item1\":5.21,\"Item2\":12576.53},{\"Item1\":5.2,\"Item2\":4891.23},{\"Item1\":5.19,\"Item2\":77.18},{\"Item1\":5.18,\"Item2\":1607.43},{\"Item1\":5.17,\"Item2\":134.92},{\"Item1\":5.16,\"Item2\":437.43},{\"Item1\":5.15,\"Item2\":56.32},{\"Item1\":5.14,\"Item2\":30.85},{\"Item1\":5.13,\"Item2\":40.55},{\"Item1\":5.12,\"Item2\":17.18},{\"Item1\":5.11,\"Item2\":4650.82},{\"Item1\":5.1,\"Item2\":7808.57},{\"Item1\":5.09,\"Item2\":157.58},{\"Item1\":5.07,\"Item2\":0.03},{\"Item1\":5.06,\"Item2\":0.32},{\"Item1\":5.05,\"Item2\":5622.61},{\"Item1\":5.03,\"Item2\":0.09},{\"Item1\":5.02,\"Item2\":1486.35},{\"Item1\":5.01,\"Item2\":159.48},{\"Item1\":5.0,\"Item2\":6063.58},{\"Item1\":4.98,\"Item2\":4.02},{\"Item1\":4.97,\"Item2\":24.88},{\"Item1\":4.96,\"Item2\":0.81},{\"Item1\":4.95,\"Item2\":171.8},{\"Item1\":4.92,\"Item2\":68.25},{\"Item1\":4.91,\"Item2\":2704.29},{\"Item1\":4.9,\"Item2\":0.98},{\"Item1\":4.89,\"Item2\":17.82},{\"Item1\":4.88,\"Item2\":153.07},{\"Item1\":4.86,\"Item2\":34.12},{\"Item1\":4.85,\"Item2\":1138.32},{\"Item1\":4.84,\"Item2\":1632.09},{\"Item1\":4.82,\"Item2\":174.32},{\"Item1\":4.8,\"Item2\":31.24},{\"Item1\":4.78,\"Item2\":1.42},{\"Item1\":4.77,\"Item2\":2.0},{\"Item1\":4.76,\"Item2\":1812.89},{\"Item1\":4.75,\"Item2\":293.33},{\"Item1\":4.73,\"Item2\":1.71},{\"Item1\":4.7,\"Item2\":14.38},{\"Item1\":4.69,\"Item2\":170.53},{\"Item1\":4.68,\"Item2\":2.05},{\"Item1\":4.65,\"Item2\":1000.87},{\"Item1\":4.61,\"Item2\":500.0},{\"Item1\":4.58,\"Item2\":12.67},{\"Item1\":4.57,\"Item2\":49.48},{\"Item1\":4.56,\"Item2\":148.15},{\"Item1\":4.55,\"Item2\":10045.73},{\"Item1\":4.53,\"Item2\":75.07},{\"Item1\":4.5,\"Item2\":16.25},{\"Item1\":4.48,\"Item2\":2.0},{\"Item1\":4.45,\"Item2\":14.0},{\"Item1\":4.41,\"Item2\":181.09},{\"Item1\":4.37,\"Item2\":4767.17},{\"Item1\":4.36,\"Item2\":228.58},{\"Item1\":4.35,\"Item2\":183.58},{\"Item1\":4.27,\"Item2\":2.0},{\"Item1\":4.25,\"Item2\":13.67},{\"Item1\":4.18,\"Item2\":0.65},{\"Item1\":4.05,\"Item2\":35427.67},{\"Item1\":4.03,\"Item2\":7429.62},{\"Item1\":4.02,\"Item2\":5025.23},{\"Item1\":4.01,\"Item2\":100.24},{\"Item1\":4.0,\"Item2\":49.0},{\"Item1\":3.94,\"Item2\":202.72},{\"Item1\":3.86,\"Item2\":206.98},{\"Item1\":3.84,\"Item2\":2.0},{\"Item1\":3.8,\"Item2\":100.0},{\"Item1\":3.63,\"Item2\":6800.98},{\"Item1\":3.62,\"Item2\":5609.55},{\"Item1\":3.5,\"Item2\":285.71},{\"Item1\":3.41,\"Item2\":0.29},{\"Item1\":3.4,\"Item2\":2.0},{\"Item1\":3.39,\"Item2\":6130.08},{\"Item1\":3.2,\"Item2\":8922.13},{\"Item1\":3.19,\"Item2\":2.0},{\"Item1\":3.03,\"Item2\":264.0},{\"Item1\":3.0,\"Item2\":53.33},{\"Item1\":2.97,\"Item2\":2.0},{\"Item1\":2.95,\"Item2\":270.8},{\"Item1\":2.9,\"Item2\":0.34},{\"Item1\":2.88,\"Item2\":100.0},{\"Item1\":2.82,\"Item2\":5.0},{\"Item1\":2.77,\"Item2\":54.15},{\"Item1\":2.64,\"Item2\":10397.2},{\"Item1\":2.5,\"Item2\":200.0},{\"Item1\":2.46,\"Item2\":0.4},{\"Item1\":2.43,\"Item2\":9450.57},{\"Item1\":2.24,\"Item2\":9168.94},{\"Item1\":2.09,\"Item2\":0.47},{\"Item1\":2.0,\"Item2\":1050.0}]}},\"isRealtime\":true,\"size\":0.5699999928474426,\"account\":\"defaultaccount\",\"asset\":-3422578227794685107,\"ID\":4419706076,\"id\":4419706076,\"datetime\":\"2022-07-01T21:11:12.743285+00:00\",\"tag\":\"TradeUpdate\",\"rid\":0,\"source\":4553081}";
            var obj = JsonConvert.DeserializeObject<TradeUpdate>(payload);

            obj.trade.orderbook.asks = obj.trade.orderbook.asks.Take(15).ToArray();
            obj.trade.orderbook.bids = obj.trade.orderbook.bids.Take(15).ToArray();

            string json = null;
            string mpack = null;
            using (var c = crono.start("JSON"))
            {
                for (var i = 0; i < 100000; i++)
                {
                    json = JsonConvert.SerializeObject(obj);
                //    var decode = JsonConvert.DeserializeObject<TradeUpdate>(payload);
                }
                c.stopAndLog(true);
            }

            using (var c = crono.start("MPACK"))
            {
                for (var i = 0; i < 100000; i++)
                {
                    var tmp = MessagePackSerializer.Serialize(obj);
                    //var g = MessagePackSerializer.Deserialize<TradeUpdate>(tmp);
                    mpack = Convert.ToBase64String(tmp);
                    var decode = MessagePackSerializer.Deserialize<TradeUpdate>(Convert.FromBase64String(mpack));
                }

                c.stopAndLog(true);
            }

            Log.console("JSON len (" + json.Length + ") vs MPACK len (" + mpack.Length + ")");
            */

            return true;
        }

        async public Task<bool> watchdog()
        {
            Log.console("Executing watchdog");

            /*foreach (var exchg in this.cramos.mod<Exchanges>().getExchanges().Values)
                exchg.setAccountIdentifer("TestStrategy");*/

            var watchdog = new PositionWatchdog(this.cramos, null);

            watchdog.verify();

            return true;
        }


        async public Task<bool> pos(string pAsset = "")
        {

            Log.file("test.log", "Test log entry");

            return true;

            var assets = this.cramos.getAssets().getSelected(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED);
            foreach (var a in assets)
            {
                var b = a.load(Cramos.RealNow().Yesterday().Yesterday());
                var ratio = (decimal)b.price / b.quoteprecision;
    //            Log.console("Asset "+ratio+"\t"+b.symbol+" "+(b.history.trades.Count()>0 ? b.price : -1)+"\t"+b.priceresolution);
            }


            return true;
            /*this.cramos.mod<DBMS>().requestPrivateDBAccessor(this);
            var dba = this.cramos.mod<DBMS>().getFor(this.GetType());
            */
            var d = this.cramos.db.Query<Position>("SELECT * from position limit 1");
            Log.info("DO", "DODODO");
         //   var q = dba.Query<Position>("SELECT * from position limit 2");

            Log.info("...", "back again");
            var done = true;

            return true;
        }

            async public Task<bool> testsync(string pAsset = "")
        {
            var asset = this.cramos.getAsset(pAsset);
            if (asset == null)
                throw new Fail("Asset not found");

            await this.mod<Sources>().syncAsset(asset, false);

            return true;

        }
        async public Task<bool> distribution(string pAsset = "")
        {
            var asset = this.cramos.getAsset(pAsset);
            if (asset == null)
                throw new Fail("Asset not found");

            asset = asset.load(Cramos.RealNow().Yesterday());

            //Utils.logDistribution(asset.history.trades.getRawBuffer());

            return true;
        }

        async public Task<bool> repair(string pParms = "")
        {
          //  Import.spawn(new Params() { workitems = new string[] { "XLM-PERP" }, start = Cramos.Now().AddDays(-3), refresh = true, label = "Repair_TEST" }).start();

            return true;
        }

        async public Task<bool> sci(string pParms = "")
        {
            /*    Konsole.info(FloatToFTX(0.000075f));
                Konsole.info(FloatToFTX(0.00015f));
                Konsole.info(FloatToFTX(1f));*/

            var test = "{\"asks\":{\"371\":0.001,\"371.25\":19.355,\"371.29\":0.001,\"371.56\":0.002,\"371.73\":0.02,\"371.75\":0.001,\"371.85\":0.009,\"371.91\":0.8,\"372\":0.002,\"372.05\":41.123,\"372.11\":0.5,\"372.16\":0.001,\"372.5\":0.001,\"373.02\":0.001,\"373.03\":56.144,\"373.06\":0.02,\"373.22\":0.056,\"373.25\":0.001,\"373.34\":0.009,\"373.54\":0.01,\"373.88\":0.001,\"374\":74.901,\"374.38\":0.02,\"374.7\":75.177,\"374.75\":0.002,\"374.82\":0.009,\"374.98\":96.73,\"375\":0.025,\"375.03\":0.01,\"375.28\":0.056,\"375.5\":0.001,\"375.61\":0.001,\"375.63\":0.8,\"375.71\":0.02,\"375.83\":0.5,\"376\":0.002,\"376.08\":89.663,\"376.25\":0.001,\"376.27\":0.025,\"376.3\":0.009,\"376.48\":0.001,\"376.53\":0.01,\"377\":0.001,\"377.04\":0.02,\"377.1\":125.114,\"377.33\":0.056,\"377.34\":0.001,\"377.55\":0.054,\"377.75\":0.001,\"377.78\":0.009,\"378\":0.002,\"378.04\":0.01,\"378.18\":91.578,\"378.21\":0.001,\"378.36\":0.02,\"378.5\":0.001,\"379.07\":0.001,\"379.15\":133.577,\"379.25\":0.001,\"379.26\":0.009,\"379.39\":0.056,\"379.69\":0.02,\"379.94\":0.001,\"380\":0.028,\"380.17\":94.904,\"380.74\":0.009,\"380.75\":0.001,\"380.8\":0.001,\"381.02\":0.02,\"381.19\":155.111,\"381.34\":1.064,\"381.44\":0.056,\"381.5\":0.001,\"381.58\":0.025,\"381.67\":0.001,\"382\":0.002,\"382.22\":0.009,\"382.25\":156.806,\"382.34\":0.02,\"382.53\":0.001,\"383\":0.001,\"383.39\":0.001,\"383.49\":0.056,\"383.67\":0.02,\"383.71\":0.009,\"383.75\":0.001,\"383.81\":0.001,\"384\":0.002,\"384.26\":0.001,\"384.5\":0.001,\"385\":0.045,\"385.12\":0.001,\"385.19\":0.009,\"385.25\":0.001,\"385.55\":0.056,\"385.99\":0.001,\"386\":0.003,\"386.32\":0.02,\"386.67\":0.009,\"386.75\":0.001},\"bids\":{\"369.9\":9.988,\"369.56\":0.001,\"369.51\":1.454,\"369.5\":10.807,\"369.49\":1.806,\"369.11\":0.056,\"369.08\":0.03,\"369\":0.271,\"368.89\":0.009,\"368.75\":0.001,\"368.7\":0.001,\"368.21\":0.003,\"368\":0.003,\"367.83\":0.001,\"367.75\":0.02,\"367.61\":0.01,\"367.41\":0.009,\"367.25\":0.001,\"367.07\":0.273,\"367.06\":0.056,\"366.99\":0.027,\"366.97\":0.001,\"366.5\":0.001,\"366.42\":25.02,\"366.3\":14.871,\"366.14\":0.01,\"366.1\":0.001,\"366\":0.002,\"365.75\":0.001,\"365.46\":36.739,\"365.24\":0.001,\"365.22\":45.0,\"365.1\":0.02,\"365\":0.182,\"364.92\":0.014,\"364.77\":1.0,\"364.68\":0.01,\"364.57\":1.0,\"364.47\":66.425,\"364.37\":0.001,\"364.25\":0.001,\"364\":0.252,\"363.84\":0.014,\"363.77\":0.02,\"363.62\":70.0,\"363.51\":0.001,\"363.5\":0.001,\"363.47\":78.748,\"363.45\":0.105,\"363.23\":0.01,\"363.2\":0.004,\"362.95\":0.056,\"362.76\":0.016,\"362.75\":0.001,\"362.64\":0.001,\"362.55\":0.056,\"362.5\":0.001,\"362.48\":71.087,\"362.44\":0.02,\"362\":0.003,\"361.78\":0.001,\"361.69\":0.016,\"361.5\":98.981,\"361.25\":0.001,\"361.16\":1.0,\"361.12\":0.02,\"361\":10.0,\"360.96\":1.0,\"360.92\":0.001,\"360.9\":0.056,\"360.62\":0.016,\"360.52\":80.269,\"360.5\":0.001,\"360.31\":0.025,\"360.05\":0.001,\"360\":13.569,\"359.96\":0.139,\"359.79\":0.02,\"359.75\":0.001,\"359.55\":129.068,\"359.19\":0.001,\"359\":0.001,\"358.84\":0.056,\"358.58\":92.077,\"358.49\":0.016,\"358.46\":0.02,\"358.32\":0.001,\"358.25\":0.001,\"358\":0.002,\"357.62\":92.992,\"357.5\":0.002,\"357.46\":0.001,\"357.43\":0.016,\"357.14\":0.02,\"356.79\":0.056,\"356.75\":0.001,\"356.66\":144.554,\"356.59\":0.001,\"356.37\":0.016,\"356.05\":0.141},\"currentCRC\":1612964383}";

          //  var obj = JsonConvert.DeserializeObject<OrderBookTracker>(test);

          //  FTXExchange.isOBValid(obj, obj.currentCRC);

            var t = 14400.55444f;

            return true;
        }


        async public Task<bool> idtest(string pPrice = "")
        {
            Log.console(this.cramos.db.getID().ToString());
            return true;
        }

        /*
        async public Task<bool> compile(string pParms = "")
        {

            new Thread(async () =>
            {

                try
                {
                
                    var obs = new OBSource(new DataCompiler(Cramos.get()));
                    
                    await obs.compile(this.cramos.getAsset("AMZN/USD"), new DateTimeOffset(2022, 06, 06, 0, 0, 0, TimeSpan.Zero));
                
                    var abs = new CandleSource(new DataCompiler(Cramos.get()));

                    await abs.compile(this.cramos.getAsset("ICP-PERP"), new DateTimeOffset(2022, 06, 18,0,0,0, TimeSpan.Zero));
                    Konsole.info("FINISHED");

                }
                catch (Exception E)
                {
                    var halt = true;
                }
            }).Start();

            return true;
        }*/
         
        
        public override void help()
        {
            Log.console("speed [samples]");
            Log.console("wipe positions|reports");
            Log.console("inspect /filepath");
            Log.console("wipe positions|reports");
            Log.console("mail subject text");
            Log.console("id");
        }
        async public Task<bool> spam(string pParms = "")
        {
             
            for (var i = 0; i < 50; i++)
            {
                Konsole.info("TEST: " + i);
                Konsole.info("TEST: " + i, Konsole.TYPE.CLUSTER);
            }

        //    this.cramos.mod<Konsole>().debug();

            return true;
        }

        async public Task<bool> id(string pParms="")
        {
            Log.console("\nRun id: " + this.cramos.getRunID()+"\n", true, false);

            return true;
        }



        async public Task<bool> mail(string pSubject="Lorem Ipsum", string pText="Body test")
        {
            
            Utils.sendMail(this.cramos.config.TargetMail, pSubject, pText);

            return true;
        }

         
        /*
        async public Task<bool> datasetspeed()
        {

            using (var c = crono.start("DatasetSpeedTest"))
            {

                DateTimeOffset start = DateTimeOffset.Now.AddDays(-302);

                for (var i = 0; i < 300; i++)
                {
                   // this.cramos.progressTick("#");
                    await this.dataset("SOL-PERP/" + start.ToString("yyyyMMdd") + ".CandleSource.packz.2");
                    start = start.AddDays(1);
                }

                c.stopAndLog(true);
            }

            return true;
        }
        */
     
        /*
        async public Task<bool> dataset(string pFile)
        {
            Log.console("Data set ("+pFile+")");

            var datafile = this.mod<Storage>().loadFileDirect(pFile);
            if (datafile == null)
            {
                Log.console("Dataset not found");
                return false;
            }

            Log.console("Minimum ("+datafile.minimum+") Maximum ("+datafile.maximum+")");
            Log.console("Trades (#"+(datafile.trades!=null ? datafile.trades.Count() : "EMPTY")+")");
            Log.console("TradeList (#" + (datafile.tradebuffer != null ? datafile.tradebuffer.Count() : "EMPTY") + ")");
            Log.console("OrderBookList (#" + (datafile.startOB != null ? datafile.startOB.Count() : "EMPTY") + ")");
            Log.console("Sequence (" + (datafile.sequence) + ")");

            if (datafile.trades != null)
                Log.console("Trades Min ("+datafile.trades.Min(x=>x.datetime)+") Max ("+datafile.trades.Max(x=>x.datetime)+")");

            if (datafile.candles != null)
            {
                foreach (var res in Candles.getResolutions())
                {
                    Log.console("Candles (" + res.ToString() + ") (#" + (datafile.candles != null ? datafile.candles[(int)res].Count() : "EMPTY") + ")");
                    Log.console("Candles Min (" + datafile.candles[(int)res].Min(x => x.datetime) + ") Max (" + datafile.candles[(int)res].Max(x => x.datetime) + ")");
                }
            }

            if (datafile.tradebuffer != null && datafile.tradebuffer.Count()>10)
            {
                Log.console("First 10 trades");

                for (var i = 0; i < 10; i++)
                {
                    //var ts = datafile.tradebuffer[i].datetime;
                    //Log.console("MS " + ts.ToUnixTimeMilliseconds());

                    Log.console("ID: " + datafile.tradebuffer[i].id + " price " + datafile.tradebuffer[i].price + " TS:" + datafile.tradebuffer[i].datetime);
                }
            }

            return true;
        }/*
        async public Task<bool> ftx()
        {
            var ex = (this.cramos.mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.FTX) as FTXExchangeClient);

            var ftx = (this.cramos.mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.FTX) as FTXExchangeClient).client();

            ex.setAccountIdentifer("TestStrategy");

            //var result = await ftx..GetSubaccountsAsync();

            var result = await ftx.TradeApi.Account.GetAccountInfoAsync();
            //var result = await ftx.GeneralApi.Subaccounts.GetSubaccountsAsync();

            return true;
        }*/

        async public Task<bool> timing()
        {

            try
            {

                Log.console("Getting ftx server time");

                double latency = 0;

                if (await this.cramos.mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.BBS).measureLatency(5))
                    latency = this.cramos.mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.BBS).getEstimatedLatency();

                var latencies = new List<double>();

                this.cramos.subscripbeToUpdates(x =>
                {

                    var now = DateTimeOffset.UtcNow;
                    //    Log.console("Update sample client time (" + now + ") vs remote time ("+x.datetime+")");
                    latencies.Add((now - x.datetime).TotalMilliseconds);

                }, true);

                Log.console("Gathering updates to measure latency");

                var tries = 10;
                while (latencies.Count < 10)
                {
                    await Task.Delay(2500);
                    if (--tries == 0)
                        break;
                }

                if (latencies.Count == 0)
                    throw new Fail("Not enough samples (" + latencies.Count() + ")");

                var remote = await this.cramos.mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.BBS).getServerTime();
                var now = DateTimeOffset.UtcNow;// Cramos.RealNow();

                if (remote.HasValue == false)
                    throw new Fail("Couldn't get server time");

                var gap = (now - remote.Value).TotalMilliseconds - latency;

                var updateLatency = latencies.Average(x => x) - gap;


                Log.console("Average latency (" + updateLatency + "ms) with wire latency (" + latency + ") on (" + latencies.Count + " samples) without timing gap (" + gap + " ms)");
            }
            finally
            {

                this.cramos.subscripbeToUpdates(null, false);
            }
            return true;
        }
        
        async public Task<bool> wireshark(string pEnabled = null)
        {

            if (pEnabled != null)
                this.cramos.mod<Network>().setWireShark(pEnabled.matchYes());

            return true;
        }

        async public Task<bool> network(string pEnabled = null)
        {

            if (pEnabled == null)
            {
           //     Log.console("Network througput (" + this.cramos.mod<Network>().getThrougput().R(2) + ") packets/s");
            }
            else
            {
                this.cramos.mod<Network>().setEnabled(pEnabled.matchYes());
            }

            return true;
        }

        async public Task<bool> speed(string[] pTokens)
        {

            await this.cramos.mod<Exchanges>().measureLatencies(pTokens.Count() == 0 ? 10 : int.Parse(pTokens[0]));

            return true;
        }

        async public Task<bool> send(string pMessage)
        {
            Bus.notify(new BroadcastUpdate(Cramos.RealNow(), pMessage ?? "EMPTY"));
            return true;
        }


        async public Task<bool> hostname()
        {
            Log.console(this.cramos.getMachine());
            return true;
        }

        async public Task<bool> label()
        {
            Log.console(this.cramos.getLabel() ?? "<EMPTY>");
            return true; 
        }
    }
}
