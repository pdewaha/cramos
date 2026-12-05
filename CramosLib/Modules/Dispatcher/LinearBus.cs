using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using Tensorflow.Eager;
using Tensorflow.Sessions;

namespace Cramos
{
    public class LinearBus : ConcurrentWorker<iUpdate>, IBus
    {              
        private Feed.IFeedReceptionFunction[] cache;
        public LinearBus(Cramos pCramos) : base (pCramos)
        {
        }

        public void start()
        {
            base.init();
            base.start();
        }

        protected override bool enqueue(iUpdate pUpdate, bool pHighPriority = false, bool pThrottle = true)
        {
            return base.enqueue(pUpdate, pHighPriority, pThrottle);
        }


        protected override bool callback(iUpdate pUpdate)
        {

            this.cramos.receiveUpdate(pUpdate);

            return true;
        }      
        

        public void notifySynchronized(iUpdate pUpdate)
        {
            Cramos.get().receiveUpdate(pUpdate);
        }

        public void notifyNetwork(iUpdate pUpdate)
        {
            if (pUpdate is ifSpoolable)
            {
                Cramos.get().mod<Network>().broadcast(pUpdate);
            }
        }

        public void broadcast(string pMessage)
        {
            notify(new BroadcastUpdate(Cramos.RealNow(), pMessage ?? "EMPTY"));
        }

        public void notify(iUpdate pUpdate)
        {
            notifyLocal(pUpdate/*, pHighPriority, pThrottle*/);
            notifyNetwork(pUpdate);                                     
        }

        public void notifyLocal(iUpdate pUpdate, bool pHighPriority = false, bool pThrottle = true)
        {
            this.enqueue(pUpdate, pHighPriority, pThrottle);
        }

        public void flush()
        {
            base.flush();
        }

        public void publishData(Asset pAsset, EXU pEXU)
        {
            this.mod<Broker>().receiveData(pAsset, pEXU);
            Feed.Instance.receiveData(pAsset, pEXU);
 
            if (this.cramos is Runner && (this.cramos as Runner).getPlan() is IDataReceivable)
                ((this.cramos as Runner).getPlan() as IDataReceivable).receiveData(pAsset, pEXU);
        }
    }
}
