using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace Cramos
{
    abstract public class ConcurrentWorker<T> : Module  
    {
        public int MAX_THREADS = 1;

        protected List<BlockingCollection<T>> highPriority;
        protected List<BlockingCollection<T>> fifo; // (new ConcurrentQueue<DataUpdate> fifo;
        protected List<Thread> consumers;
        protected bool running;
        protected int threadCount;
        protected bool buffering;
        protected long bufferedCounter;
        public ConcurrentWorker(Cramos pCramos) : base(pCramos)
        {
            this.running = false;
            this.highPriority = new List<BlockingCollection<T>>();
            this.fifo = new List<BlockingCollection<T>>();
            this.consumers = new List<Thread>();
            this.buffering = false;
        }

        async public Task setBuffering(bool pEnabled, bool pFlushOnEnable=false)
        {
            if (this.buffering == pEnabled)
                return;

            Log.debug("NETWORK", "Setting network buffering to (" + pEnabled + ")");

            this.buffering = pEnabled;

            if (this.buffering && this.consumers.Count > 0)
            {
                await Task.Delay(500);
                this.abortFetchers();
            }             
                
            if (this.buffering == false && this.consumers.Count() == 0) 
            { 
                populateFetchers();
            }

            this.bufferedCounter = this.getQueueSize();

            if (this.mod<Network>().flush() == false)
                throw new Fail("Couldn't flush network");

        }


        public override bool flush()
        {
            base.flush();
            
            foreach (var i in this.fifo)
                while (i.TryTake(out _)) { }

            foreach (var i in this.highPriority)
                while (i.TryTake(out _)) { }

            return true;
        }

        public List<T> getQueuedItems()
        {
            var result = new List<T>();

            foreach (var queue in this.highPriority) {
                while (queue.Count > 0)
                {
                    T item = default(T);
                    queue.TryTake(out item);
                    if (item != null)
                    {
                        result.Add(item);
                    }
                }
            }

            foreach (var queue in this.fifo)
            {
                while (queue.Count > 0)
                {
                    T item = default(T);
                    queue.TryTake(out item);
                    if (item != null)
                    {
                        result.Add(item);
                    }
                }
            }

            this.bufferedCounter -= result.Count();

            return result;
        }

        protected abstract bool callback(T pPayload);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool hasData()
        {
            if (this.buffering)
                return this.bufferedCounter > 0;

            return (this.fifo.Count > 0 && this.fifo[0].Count > 0) || (this.highPriority.Count > 0 && this.highPriority[0].Count > 0) || (getQueueSize() > 0);
        }

        public virtual long getQueueSize()
        {
            return (this.fifo.Count() == 0 ? 0 : this.fifo.Sum(x => x.Count())) + (this.highPriority.Count() == 0 ? 0 : this.highPriority.Sum(x => x.Count()));
        }
        /*
        public void setDirectCoupling(Func<Update, bool> pCallback)
        {
            this.directBinding = pCallback;
        }*/

        async public override Task<bool> init()
        {

            return true;
        }

        async public override Task close()
        {
            this.running = false;
            this.abortFetchers();
        }

        async override public Task<bool> start()
        {
            if (await base.start() == false)
                return false;

            this.running = true;
            this.threadCount = 1;

            for (var i = 0; i < this.threadCount; i++)
            {
                this.fifo.Add(new BlockingCollection<T>(new ConcurrentQueue<T>()));
                this.highPriority.Add(new BlockingCollection<T>(new ConcurrentQueue<T>()));
            }

            if (this.buffering==false)
                this.populateFetchers();

            return true;
        }

        async public Task waitTillEmpty()
        {
            var counter = 10;

            do
            {
                Log.info("CRAMOS", "Flushing (" + this.GetType().Name + ") queue has (" + this.getQueueSize() + ") items");
                await Task.Delay(500);

            } while ((this.getQueueSize() > 0) && --counter>0);

            if (counter<=0)
                Log.error("CRAMOS", "Flushing failed with ("+ this.getQueueSize()  + ") remaining items in ("+  this.GetType().Name + ")");

        }

        private void abortFetchers()
        {
            try
            {
                Log.debug("WORKER", "Aborting fetchers in concurrentworker (" + this.GetType().Name + ")");

                foreach (var consumer in this.consumers)
                {
                    if (consumer.ThreadState == ThreadState.Running)
                    {
                        Log.debug("WORKER", "Detected stubborn thread");                        
                    }
                }

                this.consumers.Clear();

            } catch (Exception ex)
            {
                Log.error("WORKER", "Received exception ("+ex.Message+") during abort of fetchers");
            } finally
            {
                this.consumers.Clear();
            }
        }

        private void threadLogic(object pIndex)
        {
            try
            {
                var index = (int)pIndex;

                while (this.buffering == false && this.running)
                {
                    T dataUpdate = default;

                    if (this.highPriority[index].TryTake(out dataUpdate) == false)
                    {
                        this.fifo[index].TryTake(out dataUpdate, 150);
                    }

                    if (dataUpdate != null)
                    {
                        try
                        {
                            /*Counters.get().
                            this.mod<Counter>().Set(this.GetType().Name + "Size", this.getQueueSize());*/
                            //this.size--;
                            this.callback(dataUpdate);
                        }
                        catch (Exception e)
                        {
                            Counters.get().IngestionException++;
                            Log.error("DISPATCHER", "Exception during emission (" + e.Message + ")", e);
                        }
                    }
                }
            }
            catch (ThreadAbortException e)
            {
                Log.debug("THREADS", "Received abort exception, exiting thread in ("+ this.GetType().Name+")");
            }
        }

        private void populateFetchers()
        {

            Log.debug("WORKER", "Populating fetchers in concurrentworker (" + this.GetType().Name + ")");

            for (var i = 0; i < this.threadCount; i++)
            {
                this.consumers.Add(new Thread(threadLogic));
                
                this.consumers.Last().Start(i);
            }
        }


        protected virtual bool enqueue(T pUpdate, bool pHighPriority = false, bool pThrottle = true)
        {

            if (running == false)
                return true;

            //    this.cramos.count("DispatcherIngestions");
            int index = (int)((pUpdate is ifHashable) ? (pUpdate as ifHashable).getHash() % this.threadCount : 0);

            var queue = this.fifo[index];

            if (pHighPriority)
                queue = this.highPriority[index];

            queue.Add(pUpdate);

            if (this.buffering)
                this.bufferedCounter++;

            if (queue.Count() > Settings.QUEUE_THROTTLE_THRESHOLD && pThrottle)
            {
               // Log.info("DISPATCHER", "Throttling.... (" + queue.Count() + ")");
                Thread.Sleep((int)Settings.QUEUE_THROTTLE_TIMEOUT);
            }

            return true;
        }
    }
}
