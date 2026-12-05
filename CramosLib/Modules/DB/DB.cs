using Dapper;
using Dapper.Contrib.Extensions;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class DB
    {

        public NpgsqlConnection connection;
        private readonly SemaphoreSlim semaphore;
        private bool useLocking;
        private Cramos cramos;
        public int accessCounter;

     

        public DB(Cramos pCramos, bool pUseLocking, NpgsqlConnection pConnection)
        {
            this.connection = pConnection;
            this.semaphore = new SemaphoreSlim(1);
            this.useLocking = pUseLocking;
            this.cramos = pCramos;
            this.accessCounter = 0;
        }

        public virtual long getID()
        {
            return this.Scalar<long>("SELECT nextval('cramosid')", new { });
        }

        public bool isBusy()
        {
            return this.semaphore.CurrentCount == 0;
        }

        private T executeContext<T>(Func<T> pCallback, string pIdentifier)
        {

            if (useLocking)
            {
               // Log.info("...", "Locking (" + this.GetHashCode() + ") ("+ (pIdentifier??"-") + ") with ("+semaphore.CurrentCount+") free slots");
                semaphore.WaitAsync().GetAwaiter().GetResult();
             //   Log.info("...", "Passed lock ("+pIdentifier+")");
            }

            try
            {
                accessCounter++;

                var result = pCallback();

                return result;
            }
            catch (Exception e)
            {
                Log.error("BROKER", "Exception in old execute context with (" + e.Message + ")", e);
                throw e;
            }
            finally
            {
                if (useLocking)
                {
                 //   Log.info("..", "Unocking (" + this.GetHashCode() + ") (" + (pIdentifier ?? "-") + ")");
                    semaphore.Release();
                }
            }

            return default(T);
        }

        public int execute(string pSQL, object pData = null)
        {
            return this.executeContext<int>(() => { return this.connection.Execute(pSQL, pData ?? new object() { }); }, pSQL);

        }

        public T get<T>(long pID) where T : class
        {
            return this.executeContext<T>(() => { return this.connection.Get<T>(pID); }, "Get ("+pID+") with type ("+typeof(T).Name+")");
        }
        public T get<T>(string pID) where T : class
        {
            return this.executeContext<T>(() => { return this.connection.Get<T>(pID); }, "Get (" + pID + ") with type (" + typeof(T).Name + ")");
        }

        public T getFirst<T>(string pSQL, object pData = null)
        {
            return this.executeContext<T>(() => { 
                var result = this.connection.QueryFirstOrDefault<T>(pSQL, pData ?? new object() { });
                return result;
            }, pSQL);
        }


        public virtual bool setExchangeOrderState(long pAssetID, ExchangeOrder.STATE pState, string pAccount)
        {
            var sql = @"UPDATE exchangeorder SET state=@state WHERE asset=@asset AND state!=@state AND account=@account";

            return this.executeContext<bool>(() => { return this.execute(sql, new { asset = pAssetID, state = (int)pState, account=pAccount }) > 0; }, "SetExchangeOrderState");
        }


        public virtual bool upsert<T>(T entity) where T : class
        {
            if (entity is null) throw new ArgumentNullException(nameof(entity));

            // Make sure this is actually NpgsqlConnection (see note above)
            var conn = (IDbConnection)this.connection;

            if (conn.State != ConnectionState.Open)
                conn.Open();

            using var tx = conn.BeginTransaction();

            try
            {
                // 1) Try update
                var updated = conn.Update(entity, tx);
                if (updated)
                {
                    tx.Commit();
                    return true;
                }

                // 2) Not found -> insert
                conn.Insert(entity, tx);

                tx.Commit();
                return true;
            }
            catch (PostgresException pgEx) when (pgEx.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                // Race: someone inserted between our Update(false) and Insert()
                tx.Rollback();

                using var tx2 = conn.BeginTransaction();
                var updated = conn.Update(entity, tx2);
                tx2.Commit();
                return updated;
            }
            catch
            {
                tx.Rollback();
                throw; // don't swallow while fixing this
            }
        }


        public virtual bool upsert2<T>(T pObj) where T : class
        {           
            return executeContext<bool>(() =>
            {
                try
                {
                    // 1. Attempt Update
                    bool updated = this.connection.Update<T>(pObj);
                    if (updated) return true;

                    // 2. If update returned false, it means the ID wasn't found. 
                    // Attempt Insert.
                    this.connection.Insert<T>(pObj);
                    return true;
                }
                catch (Exception ex)
                {
                    // Log the actual error (e.g., column 'X' does not exist)
                    Log.error("DB", $"Upsert failed for {typeof(T).Name}: {ex.Message}");
                    return false;
                }
            }, "Upserting (" + typeof(T).Name + ")");
        }

        public virtual bool insert<T>(T pObj) where T : class
        {

            var result = this.executeContext<long>(() =>
            {
                return this.connection.Insert<T>(pObj);
            }, "Inserting ("+typeof(T).Name+")");

            return result >= 0;
        }

         

        public bool setLogged(bool pLogged)
        {

            Log.info("DB", "Setting all tables to logged (" + pLogged.ToString() + ")");
            var sql = "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' or  table_schema = 'candles' or table_schema='trades'";

            var tables = this.connection.Query<String>(sql);
            var alter = "ALTER TABLE {0} SET {1}";
            var mode = pLogged ? "LOGGED" : "UNLOGGED";

            foreach (var table in tables)
            {

                sql = string.Format(alter, table, mode);
                var result = this.executeContext<int>(() => { return this.connection.Execute(sql); }, "Altering Logged Tables");
                Log.debug("DB", "Setting table [" + table + "] to (" + mode + ")");
            }

            Log.info("DB", "Set (" + tables.Count() + ") tables to " + mode);

            return true;
        }
        /*
        public bool save(ExchangeOrder pOrder, string pAccount)
        {
            pOrder.account = pAccount;
            Log.debug("DB", "Saving order (" + pOrder.id + ") for asset (" + pOrder.asset + ") on account ("+pAccount+")");

            return this.upsert<ExchangeOrder>(pOrder);
        }
        */

        public bool save(Asset pAsset)
        {
            Log.debug("DB", "Saving asset (" + pAsset.fqsymbol + ") ("+pAsset.id+") of type ("+pAsset.getType()+")");

            pAsset.updated = Cramos.Now();

            if (this.upsert<Asset>(pAsset) == false)
                return false;

            return true;
        }


        public List<Asset> loadAssets()
        {
            return this.executeContext<List<Asset>>(() => { return this.connection.GetAll<Asset>().ToList(); }, "Loading Assets");
        }



        public List<dynamic> Query(string pSql, object pParms = null)
        {
            return this.executeContext<List<dynamic>>(() => { return this.connection.Query(pSql, pParms).ToList(); }, pSql);
        }

        public List<T> Query<T>(string pSql, object pParms = null) where T : class
        {
            return this.executeContext<List<T>>(() =>
            {
                try
                {
                    return this.connection.Query<T>(pSql, pParms).ToList();
                }
                catch (Exception e)
                {
                    Log.error("SQL", "Error (" + e.Message + ")");
                }
                return null;
            }, pSql);
        }

        public PlanData loadPlanData(long pID)
        {
            return this.getFirst<PlanData>("SELECT * FROM plan where id = @id", new { id = pID });
        }

        public int? Scalar(string pSQL, object pParams = null)
        {
            return this.Scalar<int>(pSQL, pParams);
        }

        public t Scalar<t>(string pSQL, object pParams = null)
        {
            return this.executeContext<t>(() => { return this.connection.ExecuteScalar<t>(pSQL, pParams ?? new object() { }); }, pSQL);
        }

        public Run loadRun(long pID)
        {
            return this.getFirst<Run>("SELECT * FROM run where id = @id", new { id = pID });
        }

        public Asset getAsset(string pExchange, string pCoin, string pQuote)
        {
            return this.getFirst<Asset>("SELECT * FROM asset WHERE lower(coin)=lower(@coin) and exchange=@exchange and lower(quote)=lower(@quote)", new { exchange = pExchange, coin = pCoin, quote = pQuote });
        }

        public Asset getAsset(string pExchange, string pSymbol)
        {
            return this.getFirst<Asset>("SELECT * FROM asset WHERE symbol=@symbol and exchange=@exchange", new { exchange = pExchange, symbol = pSymbol });
        }
        /*
        public Asset loadAsset(long pID, DateTimeOffset? pPointInTime = null, Asset pAsset = null)
        {
            var pointInTime = pPointInTime ?? Cramos.RealNow();

            Log.info("ASSETS", "Loading asset (" + pID + ") with point in time (" + pointInTime + ")");

            var asset = pAsset ?? this.get<Asset>(pID);
            if (asset == null)
                return null;


            var hasData = (asset.maximum.HasValue && asset.minimum.HasValue);

            asset.history = new History(asset.id);

            foreach (var resolutions in Candles.getResolutions())
                asset.history.candles[(int)resolutions.Key] = new Candles(asset.id, resolutions.Key, new List<Candle>());

            if (hasData == false)
                return asset;

            foreach (var resolutions in Candles.getResolutions())
            {
                using (crono.start("LoadCandlesInAsset"))
                {
                    asset.history.candles[(int)resolutions.Key] = loadCandles(asset.id, resolutions.Key, resolutions.Value, pointInTime);
                }
            }

            using (crono.start("LoadDataPointsInAsset"))
            {
                asset.history.loadDataPoints(this.getTradesBacklog(pointInTime, asset, Settings.MIN_HISTORY_DATAPOINT_DEPTH));
                asset.position = this.getPosition(asset.id);

            }
            var latestDateTime = asset.history.getLatestDataPoint()?.datetime;

            Log.debug("ASSETS", "Asset (" + asset.fqsymbol + ") loaded with checkpoint (" + asset.getCheckpoint().ToString() + ") with latest datapoint (" + (latestDateTime?.ToString() ?? "NONE") + ")");

            asset.price = asset.history.datapoints.Count() > 0 ? asset.history.datapoints[0].price : 0d;

            return asset;
        }
        */
        public virtual ExchangeOrder getOrderByRid(OrderUpdate pUpdate, long pAssetID)
        {
            var result = this.getFirst<ExchangeOrder>("SELECT * FROM exchangeorder WHERE rid is not null and asset=@asset and rid = @rid LIMIT 1", new { rid = pUpdate.rid, asset = pAssetID });
            if (result != null)
                return result;

            return null;
            /*
            if (pUpdate.price.HasValue == false)
                return null;
            
            // FTX inconvenience, trigger orders, create new orders with new ids, no way to track, hueristic needed
            var orders = this.Query<ExchangeOrder>("SELECT * FROM exchangeorder WHERE asset = @asset and state=@state ORDER BY id DESC", new { asset = pAssetID, state = (int)ExchangeOrder.STATE.OPEN });
            if (orders == null || orders.Count() == 0)
                return null;

            if (orders.Count() == 1)
                return orders.First();
            /*
            if ((pPosition.isLong() && pUpdate.price > pPosition.price) || (pPosition.isShort() && pUpdate.price < pPosition.price))                
                return orders.Where(x => x.getType() == ExchangeOrder.TYPE.TAKEPROFIT).FirstOrDefault();

            if ((pPosition.isLong() && pUpdate.price < pPosition.price) || (pPosition.isShort() && pUpdate.price > pPosition.price))
                return orders.Where(x => x.getType() == ExchangeOrder.TYPE.MOVING_STOPLOSS || x.getType() == ExchangeOrder.TYPE.STOPLOSS).FirstOrDefault();
            */
            /*
            var order = new ExchangeOrder()
            {

            };


            return this.upsert<ExchangeOrder>(order) ? order : null;*/
        }



        
        public virtual List<PNL> loadPNLs(long pRunID)
        {
            var sql = @" 
                        SELECT * 
                        FROM pnl
                        WHERE runid = @runid
                        ORDER BY created ASC";

            var result = this.Query<PNL>(sql, new { runid = pRunID });

            return result == null ? null : result.ToList();
        }



        /*
        public Candles loadCandles(long pID, Candles.RES pResolution, long pDepth, DateTimeOffset pPointInTime)
        {
            var sql = @" 
                        SELECT * 
                        FROM candle
                        WHERE       asset = @asset
                                AND resolution = @resolution
                                AND timeindex <= @timeindex
                        ORDER BY timeindex DESC
                        Limit @depth;";

            var timeIndex = Utils.getIndex(pPointInTime, pResolution);

            var set = this.Query(sql, new
            {
                asset = pID,
                resolution = (int)pResolution,
                depth = pDepth,
                timeindex = timeIndex
            });

            if (set == null)
                return null;

            var result = new List<Candle>();
            var depth = pDepth;

            foreach (var item in set)
            {
                var candle = new Candle(item.asset, (Candles.RES)item.resolution, item.starttime, item.stoptime, item.open, item.close, item.high, item.low, item.volume, item.metrics, item.computed, item.captures);
                candle.fixSizes();
                result.Add(candle);
            }

            return new Candles(pID, pResolution, result.OrderBy(x => x.timeindex).ToList());
        }
        */
        public bool unsubscribe()
        {
            return true;
        }

        virtual public void close()
        {

            if (this.connection != null)
                this.connection.Close();

            Thread.Sleep(250);

        }
        /*
        virtual public List<Trade> getTradesBacklog(DateTimeOffset pPointInTime, Asset pAsset, long pCount)
        {
            var result = new List<Trade>();
            var start = pPointInTime;//  Cramos.RealNow();

            do
            {

                var sql = @"                
                                SELECT * 
                                FROM trade_{0}
                                WHERE asset=@asset AND datetime < @pointintime
                                ORDER BY id DESC 
                                LIMIT @limit";

                sql = String.Format(sql, start.ToString("yyyy_MM_dd"));

                var dataset = this.Query(sql, new { asset = pAsset.id, limit = (pCount - result.Count()), pointintime = pPointInTime });

                if (dataset == null)
                    return result;

                foreach (var row in dataset)
                {
                    var trade = new Trade() { id = row.id, asset= row.asset, datetime=row.datetime, price=row.price, size=row.size, metrics = row.metrics, computed = row.computed };
                    trade.fixSizes();
                    result.Add(trade);
                }

                start = start.AddDays(-1);

            } while (result.Count() < pCount && start > pPointInTime.AddDays(-14));

            return result.OrderBy(x => x.datetime).ToList();
        }
        */

        public void setTriggers(bool pEnabled)
        {
            
            //this.execute("SET session cramos.bulkload to '" + (pEnabled ? "FALSE" : "TRUE") + "'");
        }

        /*
        public bool setLastBoiledFor(List<Candle> pUpdates)
        {
            var assets = pUpdates.Select(x => x.asset).Distinct().ToList();

            if (assets.Count == 0)
                return true;

            var sql = string.Format(@"UPDATE asset set lastboiled=@ts WHERE id in ({0})", string.Join(',', assets));

            this.execute(sql, new { ts = pUpdates.Max(x => x.start) });


            return true;
        }*/

    }
}



/*
   public DateTimeOffset? getLowestPossibleSyncTime(Assets pAssets, Type pDemander = null)
   {

       if (pAssets.Count(true, false) == 0)
           return null;

       // loads the most recent coherent date lastsync
       var sql = @"
                       SELECT  lastsynced as sync, 
                               coalesce(lastboiled, minimum) as boiled,
                               minimum,
                               maximum

                       FROM assetdates
                       WHERE id in ({0})";

       sql = string.Format(sql, String.Join(',', pAssets.generateWhitelist(false)));

       var times = this.connection.QueryFirstOrDefault(sql);

       Log.debug("SYNC", "Sync timeframe results (" + (times.sync ?? "EMPTY") + ") sync (" + (times.boiled ?? "EMPTY") + ") boiler");// + (times.oldest ?? "EMPTY") + ") oldest (" + (times.freshest ?? "EMPTY") + ") freshest"); ;

       if (times == null)
           return null;

       if (pDemander == typeof(Relay))
           return times.sync < Utils.roundToDay(Cramos.RealNow()) ? null : times.sync;

       if (pDemander == typeof(Boiler) || pDemander == typeof(Console))
       {
           var result = (times.boiled as DateTime?);
           return result.HasValue ? result.Value.AddHours(-2) : null;
       }

       if (pDemander == typeof(Trader))
       {
           var result = (times.boiled as DateTime?);

           return result.HasValue && result.Value >= Utils.roundToDay(Cramos.RealNow()) ? result.Value.AddHours(-2) : null;
       }

       if (pDemander == typeof(IMPORTER))
           return times.sync;

       // LABEL, SIMULATOR => explicit

       return null;
   }
   */

/*
public bool verifyAsset(Asset pAsset, int pLookbackPeriodInDays)
{

var sql = @"
          SELECT count(*) 
          FROM candle 
          WHERE       resolution=@res 
                  AND asset=@asset 
                  AND timeindex>=@timeindex
                  AND metrics[@index]!=0";

var lookback = Math.Abs(pLookbackPeriodInDays);

var result = this.executeContext<int?>(()=> {
  return this.connection.ExecuteScalar<int?>(sql, new
  {
      res = (int)Candles.RES.I_1h,
      asset = pAsset.id,
      timeindex = Utils.getIndex(Utils.roundToDay(Cramos.RealNow()).AddDays(-lookback), Candles.RES.I_1h),
      index = (int)Indicators.DailyCapture.rank
  });
});

return result.HasValue && result.Value == lookback;
}*/
