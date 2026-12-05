using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace Cramos
{
    abstract public class ConcurrentBlockWorker<T> : ConcurrentWorker<T> where T : class
    {
        public const int DEFAULT_BUFFER_SIZE = 5000;
        public const int DEFAULT_FLUSHTIMEOUT = 100;
        
        private List<T> block;
        protected int bufferSize;
        private SemaphoreSlim semaphore;
        // private DateTimeOffset lastCallbackTS;
        protected int interval;

        public ConcurrentBlockWorker(Cramos pCramos) : base(pCramos)
        {
            this.block = new List<T>();
            this.bufferSize = DEFAULT_BUFFER_SIZE;
            this.semaphore = new SemaphoreSlim(1);
            this.interval = DEFAULT_FLUSHTIMEOUT;
        }     

        public override long getQueueSize()
        {
            return base.getQueueSize() + this.block.Count;
        }

        async public override Task<bool> start()
        {
            if (await base.start() == false)
                return false;

            return this.configure();
        }

        protected virtual bool configure()
        {
                 
            this.cramos.addTimer(this.GetType().Name + "Callback"+this.GetHashCode(), interval, async () => {
                if (this.semaphore.CurrentCount>0)
                    this.flush();
            });
            
            return true;
        }

        public override bool flush()
        {
            if (base.flush() == false)
                return false;
            
            try
            {
                this.semaphore.Wait();
                /*
                if (this.block.Count()>0)
                    Log.debug("BLOCKWORKER", "Flushing (" + this.block.Count() + ") items");
                */

                //  Historizer.seen += this.block.Where(x => x is ComputationUpdate).Count();

                var payload = this.block.ToArray();
                this.block.Clear();

                if (payload.Count()>0 && this.callback(payload) == false)
                {
                    Log.debug("BLOCKWORKER", "Received false from callback");
                }
            }
            catch (Exception e)
            {
                Log.error("BLOCKWORKER", "Error during flush on blockWorker (" + e.Message + ")", e);
            }
            finally
            {
                this.semaphore.Release();
            }

            return true;
        }

        protected override bool callback(T pPayload) 
        {
            try
            {
                this.semaphore.Wait();

                this.block.Add(pPayload);               

            }
            catch (Exception e)
            {
                Log.error("BLOCKWORKER", "Error during callback on blockWorker ("+e.Message+")", e);
            }
            finally
            {
                this.semaphore.Release();
            }

            return true;
        }


        public virtual bool enqueue(T pUpdate, bool pHighPriority = false, bool pThrottle = true)
        {
            if (running == false)
                return true;

            if (base.enqueue(pUpdate, pHighPriority, pThrottle) == false)
                return false;

            if (this.block.Count() > Settings.QUEUE_THROTTLE_THRESHOLD && pThrottle)
            {
                //Log.info("DISPATCHER", "Throttling.... (" + block.Count() + ")");
                Thread.Sleep((int)Settings.QUEUE_THROTTLE_TIMEOUT);
            }

            return true;
        }
        public abstract bool callback(T[] pPayload);
    }    
}
