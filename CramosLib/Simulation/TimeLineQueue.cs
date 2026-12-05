using DynamicObj;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using static Cramos.TimeLineQueue;
using static Slapper.AutoMapper;

namespace Cramos
{
    public class TimeLineQueue
    {     
        private PriorityQueue<(DateTimeOffset timing, object payload), DateTimeOffset> queue;
        private PriorityQueue<(DateTimeOffset timing, object payload), DateTimeOffset> whitelist;     
        
        public TimeLineQueue()
        {
            this.queue = new PriorityQueue<(DateTimeOffset timing, object payload), DateTimeOffset>();
            this.whitelist = new PriorityQueue<(DateTimeOffset timing, object payload), DateTimeOffset>();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (DateTimeOffset timing, object payload) Peek()
        {
            return this.queue.Peek();
        }

        public (DateTimeOffset timing, object payload) Dequeue()
        {            
            return this.queue.Dequeue();
          
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void enqueue(iUpdate pUpdate, long pLatency)
        {
            this.enqueue(pUpdate.datetime.AddTicks(pLatency), pUpdate, false);
        }

        public (DateTimeOffset timing, object payload) popWhitelist()
        {
            return this.whitelist.Dequeue();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int WhitelistCount()
        {
            return this.whitelist.Count;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Count()
        {
            return this.queue.Count;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void enqueue(TaskCompletionSource pUpdate, DateTimeOffset pPIT, string pLabel, long pLatency, bool pWhiteList)
        {
            this.enqueue(pPIT.AddTicks(pLatency), pUpdate, pWhiteList);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void enqueue(DateTimeOffset pTiming, object pItem, bool pWhitelist)
        {
            this.queue.Enqueue((pTiming, pItem), pTiming);

            if (pWhitelist)
                this.whitelist.Enqueue((pTiming, pItem), pTiming);
        }
    }
}









