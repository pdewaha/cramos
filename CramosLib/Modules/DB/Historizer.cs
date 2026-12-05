using Dapper;
using Newtonsoft.Json;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace Cramos
{/*
    public class Historizer : ConcurrentBlockWorker<Update>
    {
        private static bool ENABLED = false;

        private Update[] queue;

        private TradeSignalProcessor processor;
        private Candles.RES shortesTimeFrame;

        public Historizer(Cramos pCramos) : base(pCramos)
        {
        }


        async public override Task<bool> init()
        {
            if (await base.init() == false)
                return false;

            //   this.requestPrivateDBAccessor();

            return true;
        }

        public override long getQueueSize()
        {
            return base.getQueueSize() + (queue != null ? queue.Count() : 0);
        }

        async public override Task<bool> start()
        {

            this.bufferSize = 20000;
            this.interval = 1750;

            this.shortesTimeFrame = Candles.getResolutions().OrderBy(x => (int)x).First();
            this.processor = new TradeSignalProcessor();

            return await base.start();
        }

        public override bool callback(Update[] pPayload)
        {
            try
            {
                //   Log.info("HISTORIZER", "Payload ("+pPayload.Length+") vs size ("+this.getQueueSize()+")");
                this.queue = pPayload;

                if (this.queue.Count() == 0)
                    return true;

                var tradeUpdates = this.queue.Where(x => x is TradeUpdate).Cast<TradeUpdate>().ToList();

                if (tradeUpdates.Count() > 0)
                {

                    using (crono.start("TradeImport"))
                    {

                        if (this.mod<ETL>().powerWriteTrades(tradeUpdates.Select(x => x.trade).ToList(), false) == false)
                        {
                            Log.error("HISTORIZER", "Couldn't historize payload on trades");
                            return false;
                        }

                        if (this.cramos.isTest())
                        {
                            Counters.get().TradesHistorized += tradeUpdates.Count();

                        }
                    }

                    var computationUpdates = pPayload.Where(x => x is ComputationUpdate).Cast<ComputationUpdate>().ToList();

                    if (computationUpdates.Count > 0)
                    {

                        Counters.get().ComputationDequeues += computationUpdates.Count();
                        //this.mod<Counter>().Count("ComputationDequeues", computationUpdates.Count());

                        using (crono.start("ComputationUpdates"))
                        {

                            if (this.mod<ETL>().updateComputations(computationUpdates) == false)

                            {
                                Log.error("HISTORIZER", "Couldn't historize computations");
                                return false;

                            }
                        }

                        Counters.get().ComputationsHistorized += computationUpdates.Count();
                        //this.cramos.mod<Counter>().Count("ComputationsHistorized", computationUpdates.Count());
                    }

                    var datafileUpdates = pPayload.Where(x => x is DatasetUpdate).Cast<DatasetUpdate>().ToList();

                    if (datafileUpdates.Count > 0)
                    {
                        foreach (var update in datafileUpdates)
                            if (update.datafile != null)
                                this.cramos.mod<Storage>().saveFile(update.asset, update.date, update.type, update.datafile);

                        Counters.get().DataFileHistorizations += datafileUpdates.Count();
                    }
                }

            }
            catch (Exception e)
            {
                Log.error("HISTORIZER", "Error during historizer callback (" + e.Message + ")", e);
            }
            finally
            {
                this.queue = null;
            }

            return true;
        }

        public override bool enqueue(Update pUpdate, bool pHighPriority = false, bool pThrottle = true)
        {

            if (ENABLED == false)
                return true;


            if (pUpdate is ifHistorizeable == false || pUpdate.isFromNetwork)
                return false;

            if (pUpdate is ComputationUpdate)
            {
                var t = pUpdate as ComputationUpdate;
                if (t.candles.Count() > 0)
                    Counters.get().EnqCandles += t.candles.Count();

            }


            return base.enqueue(pUpdate, pHighPriority, pThrottle);
        }

        async public override Task close()
        {
            await base.close();

        }
    }*/
}
