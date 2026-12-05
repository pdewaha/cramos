using CommandLine;
using Dapper;
using MathNet.Numerics;
using Newtonsoft.Json;
using Npgsql;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class Spooler : Module
    {
        public const bool SEQUENTIALIZE = false;

        protected Assets assets;
        protected List<Asset> whitelist;

        protected bool subscribed;
        protected Thread fetcher;


        protected DateTimeOffset currentDate;

        public Spooler(Cramos pCramos) : base(pCramos)
        {
        }

        async public override Task<bool> init()
        {

            return true;
        }

        public bool start(DateTimeOffset? pStart, DateTimeOffset? pStop, Action<List<Asset>, LineUp> pCallback, bool pSynchroneous = false)
        {
            this.assets = this.cramos.getAssets();
            this.whitelist = this.assets.getSelected(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED | Asset.FLAGS.SANE).ToList();
            this.subscribed = true;

            if (this.whitelist.Count() == 0)
            {
                Log.error("SPOOLER", "No valid assets found to spool");
                return false;
            }

            long? firstItem = null;
            long? lastItem = null;

            var stop = Utils.roundToDay(Utils.Min(pStop, Utils.roundToDay(Cramos.RealNow())));

            this.fetcher = new Thread(async () =>
            {
                Log.info("SPOOLER", "Starting candle sync @ (" + (pStart == null ? "none" : pStart.ToString()) + ") with whitelist size (" + this.whitelist.Count() + ")");

                var start = Utils.roundToDay(pStart ?? Cramos.RealNow());

                this.currentDate = start;

                var haveData = pStart != null;
                var fetchQueue = new Queue<DiskSpoolDriver>();

                if (subscribed && haveData)
                    fetchQueue.Enqueue(DiskSpoolDriver.launch(this, this.currentDate, Feed.Instance));

                long dps;

                while (subscribed && haveData && Utils.roundToDay(this.currentDate) <= stop)
                {
                    var fetcher = fetchQueue.Dequeue();

                    using (var c = crono.start("IOWaiting"))
                    {
                        fetcher.executor.Join();
#if !RELEASE
                        Log.debug("SPOOLER", "IO Waiting time " + c.getPrettyRuntime());
#endif
                    }

                    haveData = fetcher.hadData.Value;

                    if (haveData)
                    {
                        Log.debug("SPOOLER", "Loaded another dataset for (" + this.currentDate + ")");

                        if (subscribed && haveData)
                        {
                            currentDate = currentDate.AddDays(1);

                            if (this.currentDate <= stop)
                            {
                                fetchQueue.Enqueue(DiskSpoolDriver.launch(this, this.currentDate, Feed.Instance));
                                if (SEQUENTIALIZE)
                                    using (crono.start("IOWaiting"))
                                        fetchQueue.Last().executor.Join();
                            }

                            var lineUp = fetcher.getLineUp();

                            Counters.get().EXUS += lineUp.remaining;

                            if (firstItem.HasValue == false)
                                firstItem = lineUp.peek().clientTS;

                            lastItem = lineUp.last().clientTS;

                            using (var c = crono.start("SpoolExecution"))
                            {
                                if (pCallback != null)
                                {
                                    pCallback(this.whitelist, lineUp);
                                }

                                Log.debug("SPOOLER", "Execution of dataset took: " + c.getPrettyRuntime());
                            }

                            var end = Utils.roundToDay(lineUp.last().serverDateTime);

                            var progress = (double)(end - start).TotalDays / ((double)(stop.Value - start).TotalDays);

                            Bus.notifyLocal(new SpoolProgressUpdate(start, stop.Value, progress));
                            //lineUp.datapoints = 0;

                            Log.debug("SPOOLER", "Spooled updates with first (" + lineUp.first().clientTS.nanos() + ") and last (" + lineUp.last().clientTS.nanos() + ") with progress (" + progress.Percent() + ")");
                        }
                    }


                };

                Log.debug("SPOOLER", "Spooled (" + Counters.get().EXUS + ") datapoints starting at (" + (firstItem.HasValue ? firstItem.Value.FromNanos().ms() : "EMPTY") + " stopped at (" + (lastItem.HasValue ? lastItem.Value.FromNanos().ms() : "EMPTY") + ")");

                Bus.notify(new MaterializedHistoryEnded(Cramos.Now())
                {
                    start = firstItem.Value.FromNanos(),
                    stop = lastItem.Value.FromNanos()
                });

            });

            if (this.whitelist.Count() == 0)
                return false;

            this.fetcher.Start();

            if (pSynchroneous)
                this.fetcher.Join();

            Log.debug("SPOOLER", "Spooler thread joined and wrapped up");

            return true;
        }

        public bool unsubscribe()
        {
            subscribed = false;
            return true;
        }
    }
}
