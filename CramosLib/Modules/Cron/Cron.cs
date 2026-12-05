using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;


namespace Cramos
{
    public class Cron : Module
    {
        class CronPad
        {

            public Action callback;
            public DateTimeOffset lastInvocation;
            public INTERVAL interval;
            public string label;
            public SemaphoreSlim semaphore;
        };

        public enum INTERVAL
        {
            Second = 1,
            FifteenSeconds = 15,
            Minute = 60,
            FiveMinutes = 300,
            FifteenMinutes = 900,
            Hourly = 3600,
            Daily = 86400
        };

        private List<CronPad> crons;

        public Cron(Cramos pCramos) : base(pCramos)
        {
            this.crons = new List<CronPad>();
        }

        public void add(INTERVAL pInterval, Action pCB, string pLabel = null)
        {

            var start = Utils.DownAlign(Cramos.RealNow(), (double)pInterval);

          //  Log.debug("CRON", "Added timer (" + (pLabel ?? "anonymous") + ") with start (" + start + ")");

            this.crons.Add(new CronPad()
            {
                interval = pInterval,
                callback = pCB,
                lastInvocation = start,
                label = pLabel,
                semaphore = new SemaphoreSlim(1)
            });
        }

        public void remove(string pLabel)
        {
            var victim = this.crons.Where(x => x.label == pLabel).FirstOrDefault();
            if (victim!=null)
                this.crons.Remove(victim);
        }

        async public Task invoke()
        {

            var now = Cramos.RealNow();

            foreach (var pad in this.crons)
            {
                var nextTime = Utils.DownAlign(pad.lastInvocation, (double) pad.interval).AddSeconds((int)pad.interval);
                var isFree = pad.semaphore.CurrentCount > 0;

                if (nextTime < now && isFree)
                {
                    try
                    {
                        if (pad.semaphore.CurrentCount == 0)
                            continue;

                        await pad.semaphore.WaitAsync();
                        
                        pad.lastInvocation = Utils.DownAlign(Cramos.RealNow(), (double) pad.interval);

                        /*if (pad.label != null)
                            Log.info("CRON", "Invoking cron callback for ("+pad.label+")");*/

                     //   Log.debug("CRON", "Invoking ("+(pad.label ?? "empty")+")");
                        pad.callback();

                    }
                    catch (Exception e)
                    {
                        Log.error("CRON", "Error calling back (" + e.Message + ") in cron", e);
                    }
                    finally
                    {                        
                        pad.semaphore.Release();
                    }
                }
            }
        }

        async public override Task<bool> init()
        {
            this.cramos.addTimer("CronCallback", 1000, async () => { await this.invoke(); });

            return true;
        }
    }
}
