using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class PriorityMultiMin
    {/*
        private PriorityQueue<EXU, DateTimeOffset> priority;

        private LineUp lineUp;

        public int Count => this.priority.Count;

        public PriorityMultiMin(LineUp pLineUp) 
        {
            this.lineUp = pLineUp;
            this.priority = new PriorityQueue<EXU, DateTimeOffset>();

            this.Clear();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public EXU get()
        {
            if (this.priority.Count == 0) 
                return null;

            var tmp = this.priority.Dequeue();

            this.pushAsset(tmp.asset);

            return tmp;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public EXU Peek()
        {
            return this.priority.Peek();
        }

        public void Clear()
        {
            this.priority.Clear();

            foreach (var k in this.lineUp.queues.Keys)
                if (this.lineUp.queues.Count > 1)
                    this.pushAsset(k);
          
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void pushAsset(long pID)
        {
            var selectedAsset = this.lineUp.queues[pID];

            if (selectedAsset.exus.Count <= selectedAsset.index)
                return;

            var candidate = selectedAsset.exus[selectedAsset.index++];

            this.priority.Enqueue(candidate, candidate.getArrivalTime());
        }*/
    }
}
