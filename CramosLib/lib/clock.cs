using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class clock
    {
        private long? lastTicks;
        private DateTimeOffset? lastClock;
        private DateTimeOffset? virtualClock;
        private bool virtualClockEnabled;
        private SemaphoreSlim semaphore;
        private string lastClockChangeExplanation;
        public static long ID;

        public clock() 
        {
            this.virtualClockEnabled = true;
            this.semaphore = new SemaphoreSlim(1);
        }

        public DateTimeOffset getRealTime()
        {

            if (this.lastTicks.HasValue && this.lastTicks == Environment.TickCount64 && this.lastClock.HasValue)
                return this.lastClock.Value;

            this.lastTicks = Environment.TickCount64; ;
            this.lastClock = DateTimeOffset.UtcNow;

            return this.lastClock.Value;
        }

        public void enable()
        {
            this.virtualClockEnabled = true;    
        }

        public bool hasVirtualClock()
        {
            return this.virtualClock.HasValue;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void setVirtualClockTo(DateTimeOffset pTime, string pExplanation, bool pBackwardCheck=true)
        {
          //ws  2022121000000378506
            try
            {
                //this.semaphore.Wait();

#if !RELEASE
                //     Log.debug("CLOCK", "VC from ("+(this.virtualClock.HasValue ? this.virtualClock.Value.ms() : "null")+") to " + pTime.ms() + " for " + pExplanation);                
#endif               
                if (pBackwardCheck && this.virtualClock.HasValue && this.virtualClock.Value.AddMilliseconds(-1) > pTime)
                {

                    Log.console("\n!!!!!!!! BACKWARDS CLOCK !!!!!!!!\n");
                    Log.console("CURRENT: " + this.virtualClock.Value.ms());
                    Log.console("NATURE: " + (this.lastClockChangeExplanation ?? "EMPTY")+ "\n");
                    Log.console("REQUESTED: " + pTime.ms());
                    Log.console("NATURE: " + pExplanation+"\n");

                
                    Log.console("Counter now: "+ID);

                    lastClockChangeExplanation = pExplanation;
                    throw new Exception("BACKWARD CLOCK");
                    var halt = true;
                    
                }

                //Log.info("XXX", pExplanation);

                LogBook.trigger(pTime);

#if !RELEASE
                
                this.lastClockChangeExplanation = (pExplanation ?? "EMPTY");
#endif
                ID++;

                /*  else
                      Log.console("SETCLOCK [" + pExplanation + "]: " + pTime + " " + pTime.Millisecond + " ms");*/
                //Log.console("Done updating VC, with spooling to " + pTime.ms() + " for " + pExplanation);
                /*
                if (pUpdateTimeLine)
                    Cramos.get().getTimeline().spoolTo(pTime);
                */
                this.virtualClock = pTime;
            }
            finally
            {
          //      this.semaphore.Release();
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DateTimeOffset getVirtualClock()
        {
            return virtualClockEnabled  && this.virtualClock.HasValue ? this.virtualClock.Value : getRealTime();
        }

    }
}
