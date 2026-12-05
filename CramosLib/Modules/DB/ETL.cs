using Dapper;
using Npgsql;
using NpgsqlTypes;

namespace Cramos
{/*
    public class ETL : Module
    {
        private NpgsqlConnection connection => db.connection;


        private SemaphoreSlim semaphore;

        public ETL(Cramos pCramos) : base(pCramos)
        {
            this.semaphore = new SemaphoreSlim(1);
        }

        async public override Task<bool> init()
        {
            this.mod<DBMS>().requestPrivateDBAccessor(this);

            return this.db != null;
        }

        public bool updateComputations(List<ComputationUpdate> pUpdates)
        {
            /*
            try
            {
                if (this.updateTradeComputations(pUpdates.Where(x => x.trade != null).ToList()) == false)
                    return false;

                var candles = pUpdates.Where(x => x.candles != null && x.candles.Count() > 0).SelectMany(x => x.candles).ToList();

                if (this.updateCandleComputations(candles) == false)
                {
                    this.db.setLastBoiledFor(candles);
                    return false;
                }


            }
            catch (Exception e)
            {
                Log.error("DBBulking", "PowerWriteCandles error (" + e.Message + ")");
                return false;
            }
            finally
            {
                //   db.close();
            }
            *//*
            return true;
        }


        public bool powerWriteCandles(Asset pAsset, List<Candle> pCandles)
        {

            using (crono.start("PumpCandles"))
            {
                try
                {
                    this.semaphore.Wait();

                    if (pCandles.Count() == 0)
                        return true;

                    foreach (var candles in pCandles.GroupBy(x => x.start.Date))
                    {
                        var stager = new DBStageCandle(this.db);
                        if (stager.execute(candles.Key, candles.ToArray()) == false)
                            return false;
                    }

                }
                catch (Exception e)
                {
                    Log.error("DB", "Couldn't powerwrite candles (" + e.Message + ")", e);
                    return false;
                }
                finally
                {
                    semaphore.Release();
                }

            }
            return true;
        }

        public bool powerWriteTrades(List<Trade> pUpdates, bool pDisableTriggers)
        {
            using (crono.start("PumpTrades"))
            {

                try
                {
                    this.semaphore.Wait();

                    var updates = pUpdates.OrderBy(x => x.id);

                    if (updates.Count() == 0)
                        return true;

                    foreach (var data in updates.GroupBy(x => x.datetime.Date))
                    {
                        var stager = new DBStageTrades(this.db);
                        if (stager.execute(data.Key, data.ToArray(), pDisableTriggers) == false)
                            return false;
                    }

                }
                catch (Exception e)
                {
                    Log.error("DB", "Couldn't powerwrite trades (" + e.Message + ")", e);
                    return false;
                }
                finally
                {
                    this.semaphore.Release();
                }
            }

            return true;
        }

        public bool updateTradeComputations(List<ComputationUpdate> pUpdates)
        {

            if (pUpdates.Count(x => x.trade != null) > 0)
            {
                using (crono.start("PumpComputations"))
                {

                    try
                    {

                        this.semaphore.Wait();
                        foreach (var trades in pUpdates.GroupBy(x => x.trade.datetime.Date))
                        {
                            var stager = new DBStageComputedTrades(this.db);

                            if (stager.execute(trades.Key, trades.Select(x => x.trade).ToArray()) == false)
                                return false;

                        }
                    }
                    finally
                    {
                        this.semaphore.Release();
                    }
                }
            }




            return true;
        }


        public bool updateCandleComputations(List<Candle> pCandles)
        {
            if (pCandles.Count() > 0)
            {
                using (crono.start("UpdateComputationCandles"))
                {
                    try
                    {
                        this.semaphore.Wait();
                        foreach (var candles in pCandles.GroupBy(x => x.start.Date))
                        {
                            var stager = new DBStageComputedCandles(this.db);

                            if (stager.execute(candles.Key, candles.ToArray()) == false)
                                return false;
                        }
                    }
                    finally
                    {
                        this.semaphore.Release();
                    }
                }
            }

            return true;
        }

        public bool saveLabels(List<Label> pLabels)
        {
            if (pLabels.Count() > 0)
            {
                using (crono.start("StoreLabels"))
                {
                    try
                    {
                        this.semaphore.Wait();

                        var stager = new DBStageLabels(this.db);

                        if (stager.execute(pLabels.ToArray()) == false)
                            return false;
                        
                    }
                    finally
                    {
                        this.semaphore.Release();
                    }
                }
            }

            return true;
        }

        async public override Task close()
        {
            await base.close();

            if (this.db != null)
                this.db.close();
        }


    }*/
}

