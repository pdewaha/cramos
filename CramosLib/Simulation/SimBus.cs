using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using Cramos;
using Tensorflow;

namespace Cramos
{
    public class SimBus : IBus
    {
        public const bool ENABLE_LATENCY = true;
        public const bool OPTIMIZED = true;

        private PriorityQueue<AssetTypeUpdate, DateTimeOffset> queue;
        public DateTimeOffset? peek => queue.Count > 0 ? queue.Peek().datetime : null;
        private Cramos cramos;
        private long latency;
        private static int cop;

        private Broker broker;
        private Accounting accounting;
        private Plan plan;
        private Feed feed;

        public SimBus(Cramos pCramos)
        {
            cramos = pCramos;
            queue = new PriorityQueue<AssetTypeUpdate, DateTimeOffset>();
        }

        public void start()
        {

            // other method
            this.broker = this.cramos.mod<Broker>();
            this.accounting = this.cramos.mod<Accounting>();
            this.feed = Feed.Instance;


            if (this.cramos is Runner && (this.cramos as Runner).getPlan()!=null)
                this.plan = (this.cramos as Runner).getPlan();

        }
 

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void publishData(Asset pAsset, EXU pUpdate)
        {
            this.broker.receiveData(pAsset, pUpdate);
            this.feed.receiveData(pAsset, pUpdate);
      //      this.accounting.receiveData(pAsset, pUpdate);

            /*if (this.plan != null)
                this.plan.receiveData(pAsset, pUpdate);*/
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void notifySynchronized(iUpdate pUpdate)
        {
            if (OPTIMIZED==false || (pUpdate is EXU == false))
            {
                Cramos.get().receiveUpdate(pUpdate);

            } 
            else
            {

                this.broker.receiveUpdate(pUpdate);
                this.accounting.receiveUpdate(pUpdate);


                if (this.plan != null)
                    this.plan.receiveUpdate(pUpdate);

            //   this.decider.receiveUpdate(pUpdate);

                /*
                foreach (var r in this.receivers)
                    r.receiveUpdate(pUpdate);

                /*if (pUpdate is AssetTypeUpdate)
                    this.cramos.mod<Decider>().getStrategyFor((pUpdate as AssetTypeUpdate).asset).receiveUpdate(pUpdate);*/
            }          
        }

        public void flush()
        {

        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void notifyLocal(iUpdate pUpdate, bool pHighPriority = false, bool pThrottle = true)
        {
            notifySynchronized(pUpdate);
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
    }
}
