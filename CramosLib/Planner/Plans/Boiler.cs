using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class Boiler : Plan
    {
        public static string TAG = typeof(Boiler).Name;

        private SimExchangeClient exchange;

        public Boiler() : base()
        {
        }


        public override bool created( )
        {
            if (base.created() == false)
                return false;

            return true;
        }

        /*

     public override Run spawnRun()
     {
         var run = base.spawnRun();
         if (run==null)
             throw new Fail("Base Spawn fail");



         var assets = this.popAssets(this.data.context.isolation ? 1 : null);
         if (assets == null || assets.Count()==0)            
             throw new Fail("No assets found");

         var minimum = assets.Min(x => x.minimum);

         if (minimum.HasValue == false)
             throw new Fail("Assets not fully imported ("+String.Join(",", assets.Where(x=>x.minimum==null).Select(x=>x.symbol).ToArray())+")");

         minimum = Utils.roundToDay(minimum.Value).AddDays(1);

         var start = Utils.roundToDay(Utils.Max((this.data.context.start ?? assets.Min(x => x.lastboiled)) ?? minimum, minimum)); // assets.Min( x=>x.minimum );

         return Run.spawn(this, assets.Select(x=>x.symbol).ToArray(), new Params()
         {
             workitems = assets.Select(x => x.symbol).ToArray(),
             livelog = this.data.context.livelog,
             logfile = this.data.context.logfile,
             start = start,
             stop = Utils.roundToDay(this.data.context.stop ?? Cramos.RealNow()),
             refresh = this.data.context.refresh,
             version = this.data.context.version,
             verbose = this.data.context.verbose,
             audit = this.data.context.audit,
         });
     }


     async public override Task<bool> executeRun(Run pRun)
     {

         if (await base.executeRun(pRun) == false)
            new Fail("Base run fail");

         this.exchange = new SimulatedExchange(this.cramos);

         var start = pRun.context.start.Value;
         var stop = pRun.context.stop ?? Utils.roundToDay(Cramos.RealNow());

         if ((stop - start).TotalDays == 0 || stop > Cramos.RealNow())
             new Fail("Invalid timeframe");

         this.assets = await getAssetsFrom(pRun);            

         Log.info("BOILER", "Running boiler for assets (" + this.assets.Count() + "), starting boiling starting (" + start + ") stopping (" + stop + ")");

         this.mod<Bus>().setDirectCoupling(receiveUpdate);

         if (pRun.context.audit)
             auditCount(pRun);

         if (await this.mod<Spooler>().start(start, stop, Spooler.TIMELINE.PAST, Spooler.SOURCE.DB, this.assets, false)==false)
            new Fail("Spooler start fail");

         return true;
     }



     public override bool runProcessActivated(Run pRun)
     {

         if (base.runProcessActivated(pRun) == false)
             return false;


         return true;
     }

     public override bool runDatasetFinished(Run pRun)
     {
         if (base.runDatasetFinished(pRun) == false)
             return false;

         foreach (var item in pRun.workitems)
         {
             var asset = this.assets.get(item);

             foreach (var candles in asset.history.candles.Values)
                 if (candles.Count()>0)
                     candles.fillUpToMidnight(Utils.roundToDay(candles.getRecent(0).datetime).AddDays(1));

             this.mod<Computer>().touchCandles(asset, pRun.context.version ?? Settings.COMPUTER_VERSION, true, true);
         }

         if (pRun.context.audit)
             auditCount(pRun);

         var symbols = String.Join("','", pRun.workitems);

         Log.info("BOILER", "Setting last boiled to ("+pRun.context.stop+") for ('"+symbols+"')");

         this.db.execute("UPDATE asset set lastboiled=@boiled WHERE symbol in ('" + symbols + "')", new { boiled = pRun.context.stop});

         this.cramos.exit(Exit.CODES.OK, "Boiler run finished");

         return true;
     }

     private void auditCount(Run pRun)
     {
         var start = pRun.context.start.Value;
         var stop = pRun.context.stop ?? Utils.roundToDay(Cramos.RealNow());
         var version = pRun.context.version ?? Settings.COMPUTER_VERSION;
         var assets = this.assets.getUsingPolicy(pRun.context.workitems);

         var trades = this.db.Scalar<int?>("SELECT count(*) FROM trade WHERE asset in (" + string.Join(",", assets.generateWhitelist(false)) + ") and datetime>=@start AND datetime < @stop and (computed[1] is null or computed[1] != @version)", new { start = start, stop = stop, version = version }) ?? 0; ;
         var candles = this.db.Scalar<int?>("SELECT count(*) FROM candle WHERE asset in (" + string.Join(",", assets.generateWhitelist(false)) + ") and starttime>=@start AND starttime < @stop", new { start = start, stop = stop, version = version }) ?? 0;

         Log.audit("BOILER", "Uncomputed count (" + string.Join(",", pRun.context.workitems) + ") have (" + trades + ") trades and (" + candles + ") candles between (" + start + ") stopping (" + stop + ")");
     }


     public override bool runProcessEnding(Run pRun)
     {
         if (base.runProcessEnding(pRun) == false)
             return false;

         return true;
     }

     public override bool runFinished(Run pRun)
     {
         if (base.runFinished(pRun) == false)
             return false;

         return true;
     }


     public override bool planFinished(STATE pState, string pError = null)
     {
         // when count full
         if (base.planFinished(pState, pError) == false)
             return false;

         return true;
     }



     public override bool receiveUpdate(iUpdate pUpdate)
     {
         if (base.receiveUpdate(pUpdate) == false)
             return false;

         if (pUpdate is TradeUpdate)
         {
             var update = pUpdate as TradeUpdate;

             this.setRunProgress(update.datetime, 1);

             this.cramos.setVirtualClockTo(update.datetime);

             var asset = this.assets.get(update.asset);

             if (asset.update(update))
             {
                 if (this.cramos.isTest())
                     this.mod<Counter>().Count("boilerTrades", 1);

                 this.mod<Computer>().compute(asset, null, false, this.run.context.version, true); 
             }
             else
             {
                 if (this.cramos.isTest())
                     this.mod<Counter>().Count("boilerTradesIgnored", 1);
             }
         }

         if (pUpdate is MaterializedHistoryEnded && this.run != null)
         {                
             this.runDatasetFinished(this.run);
         }


         return true;
     }
     */
        public static Plan spawn(Params pParams = null, string pLabel=null)
        {
            return Plan.spawn<Boiler>(pParams, pLabel);
        }

    }
}
