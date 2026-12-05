using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{/*
    public class Queue
    {
        private Queue<Update> queue;
        private SemaphoreSlim semaphore;
        private Func<Update, bool> callback;

        public Queue(Func<Update, bool> pCallback)
        {
            this.queue = new Queue<Update>();
            this.semaphore = new SemaphoreSlim(1);
            this.callback = pCallback;
        }

        public void enqueue(Update pUpdate)
        {
            this.queue.Enqueue(pUpdate);

        //    Log.debug("QUEUE", "Adding (" + pUpdate.GetType().Name + ") to queue of size (" + this.queue.Count() + ")");

            if (this.semaphore.Wait(0) == false)
                return;

            try
            {
                do
                {
                    var item = this.queue.Dequeue();
                    
                    this.callback(item);

               //    Log.debug("QUEUE", "Queue size now (" + this.queue.Count() + ")");

                } while (this.queue.Count() > 0);

            }
            catch (Exception ex)
            {
                Log.error("QUEUE", "Exception in queue item execution (" + ex.Message + ")");
            }
            finally
            {
                this.semaphore.Release();
            }
        }
    }*/
}
