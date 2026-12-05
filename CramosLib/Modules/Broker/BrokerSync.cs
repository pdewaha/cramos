using CryptoExchange.Net.Objects;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Concurrent;

namespace Cramos
{
    public class BrokerSync : co
    {
        public static bool SYNCHRONIZE = true;
        public int counter;
        public int roundTripCounter;
        public Asset asset;
        public AutoResetEvent arevent;
        private SemaphoreSlim semaphore;
        private int waits, releases;

        public BrokerSync(long pAssetID)
        {
            this.asset = Cramos.get().getAsset(pAssetID);
            this.arevent = new AutoResetEvent(false);
            this.semaphore = new SemaphoreSlim(2);
        }

        public void waitSemaphore(string pWhy=null)
        {
#if !RELEASE
            this.waits++;
            if (Timeline.DEBUG)
                Log.debug("BrokerSync", "BrokerSync WAIT (#" + this.waits + ") for (" + this.asset.fqsymbol + ") ("+pWhy+")");
#endif
            this.semaphore.Wait();
        }

        public void releaseSemaphore(string pWhy=null)
        {
#if !RELEASE
            this.releases++;
            if (Timeline.DEBUG)
                Log.debug("BrokerSync", "BrokerSync RELEASE (#"+this.releases+") for (" + this.asset.fqsymbol+ ") ("+pWhy+")");
#endif
            this.semaphore.Release();
        }

        public void decrement()
        {
            if (SYNCHRONIZE)
            {
                
                lock (this)
                {

                    this.counter--;
                    this.roundTripCounter--;

#if !RELEASE
                    Log.debug("BROKERSYNC", "Decremented counter for (" + this.asset + ") to ("+this.counter+")");
#endif

                    if (this.counter == 0)
                    {
#if !RELEASE
                        Log.debug("BROKERSYNC", "Freeing synch for (" + this.asset + ")");
#endif

                        this.arevent.Set();
                    }
                }
            }
        }

        public void expect(int pEvents)
        {
            this.counter = pEvents;
            this.roundTripCounter = 2*pEvents;

#if !RELEASE
            Log.debug("BROKERSYNC", "Incremented counter for (" + this.asset + ") to ("+this.counter+")");
#endif
        }

        public void wait()
        {
            if (SYNCHRONIZE) 
                this.arevent.WaitOne();
        }
    }
}
