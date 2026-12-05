using MemoryPack.Compression;
using MemoryPack;
using SharpLearning.Optimization;
using System.Globalization;
using Tensorflow;
using Cramos.Strategies;
using static Slapper.AutoMapper;
using Tensorflow.IO;
using Newtonsoft.Json;
using Cramos.Framework.lib;
using System.Reflection;
using static TorchSharp.torch.utils;
using Bybit.Net.Enums.V5;
using Bybit.Net.Enums;
using static Cramos.SimExchange;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Cramos.Commands
{
    public class lab : Command
    {
        public const int VERSION = 1;

        // lab testvars model=PriceTrendModel sample=[1,2] lookahead=5 DOTUSDT-BBF
        //
        async public Task<bool> test()
        {
            this.cramos.setAccount("TestStrategy");

            var limittp = (Decimal?)10.5;

            var client = (this.cramos.mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.BBF) as ByBitFuturesClient).trader();

            var tpOrderType = OrderType.Limit;
            var tpLastPrice =TriggerType.LastPrice;

            var callResult = await client.PlaceOrderAsync(
              Category.Linear,
              "DOTUSDT",
              OrderSide.Buy,
              NewOrderType.Market ,
              1,
              null, // price
              false, // leverage
              null,  // Trigger Direction
              null, // OrderFilter
              null, // triggerPrice
              null, // triggerBy
              null, // orderlv
              TimeInForce.GoodTillCanceled,
              PositionIdx.OneWayMode,
              null, //localid
              tpOrderType, // TP Order type
              limittp,
              limittp,
              null, //pImmediateSL != null ? OrderType.Limit : null,
              null,
              null, //pImmediateSL,
              tpLastPrice,
              null, //pImmediateSL != null ? TriggerType.LastPrice : null,
              false, // reduce
              null, // Close on trigger
              false,
              StopLossTakeProfitMode.Partial,
              SelfMatchPreventionType.CancelTaker,
              null);
          
            if (callResult.Success == false)
                Log.console("Failed "+callResult.Error);
            else
                Log.console("Good");

            return true;
        }

     
        public class subtesting : testing
        {
            [Feature()]
            public double t { get; set; }
        }

        public class testing : Context
        {
           
            public testing()
            {

            }
            public double sampleValue { get; set; }

        }
        async public Task<bool> testvars(string[] pTokens)
        {
            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return true;
            }

            parms.workitems = this.cramos.getAssets().getUsingPolicy(parms.workitems).getSelected().ToSymbols();

            //parms.set("SAMPLE", "VALUE");

            parms.save = true;

            var json = JsonConvert.SerializeObject(parms);

            var pms = JsonConvert.DeserializeObject<Params>(json);

            var t = new testing();

         //   pms.Variables.setInstance("sampleValue", pms.Variables.parseFor(pms.Variables.getExpression("sampleValue")).First());

      //      t.setVarsFromParams(pms);

            pms.dumpContext();

            Log.console("T");
            t.dumpContext();

            return true;
        }

        async public Task<bool> jj(string[] pTokens)
        {
            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return true;
            }

            parms.workitems = this.cramos.getAssets().getUsingPolicy(parms.workitems).getSelected().ToSymbols();

            //parms.alpha = new double[] { 1, 2 };
            var json = JsonConvert.SerializeObject(parms);

            var pms = JsonConvert.DeserializeObject<Params>(json);

            return true;
        }
        // lab pa model=PriceTrendModel sampleValue = test lookahead=5 DOTUSDT-BBF
        async public Task<bool> pa(string[] pTokens)
        {
            /*
            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return true;
            }

            parms.workitems = this.cramos.getAssets().getUsingPolicy(parms.workitems).getSelected().ToSymbols();

            //    var haveStrategy = parms.strategy != null && Strategy.classOrStrategyExists(parms.strategy);
            var haveModel = parms.model == null || Utils.classExists<Model>(parms.model);

            var json = JsonConvert.SerializeObject(parms);

            var model = Utils.getInstance<PriceTrendModel>(parms.model);
            if (model == null)
                return false;


            var test1 = model.lookahead;
            //var test = model;
            //var sig = model.getVarSignature();
            var hash = model.hash();
            var dlims = model.getDimensions(Fabric.STAGE.LABELING);
            var dfims = model.getDimensions(Fabric.STAGE.FEATUREBUILDER);

            model.parms = parms;

            var testb = model.lookahead;
           // var testa = model.sampleValue;
            //var sig1 = model.getVarSignature();
            var hash2 = model.hash();
            */
            return true;
        }

        public override void help()
        {
            Log.console("lab version");
        }

      
        async public Task<bool> start()
        {

            //plan fabric model = ShortTermBTCTrend ml = true labeling = true output = generictrend logfile = genericmodel logging = true start = -100 stop = -95 ETHUSDT - BBF

            return true;
        }
        async public Task<bool> version()
        {

            Log.console("Lab version ("+VERSION+") in cramos version (" + Settings.VERSION + ")");

           return true;
        }
    }
}