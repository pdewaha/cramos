using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks; 
using System.Runtime.CompilerServices;
using MathNet.Numerics;

namespace Cramos
{
    public class LineUp
    {
        public static bool USE_MERGE_SORT = true;

        public class pad
        {
            public int index;
            public List<EXU> exus;
        }


        public long datapoints;

        private pad firstPad;
        public Dictionary<long, pad> queues;
        private int queLen;

        private FastMultiMin heap;
        private FastDualMin dual;
     //   public int remaining;


        private List<EXU> exus;
        private int pointer;
        public int remaining;
        private int len;
  
        public LineUp()
        {
            this.queues = new Dictionary<long, pad>();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public EXU get()
        {
            if (USE_MERGE_SORT)
            {
                this.remaining--;
                return this.exus[pointer++];
            }
 
            this.remaining--;
            this.datapoints++;

            if (this.queLen == 1)
                return this.firstPad.exus[this.firstPad.index++];

            if (this.queLen == 2)
            {
                var tmp = this.dual.get();
                //Log.console("RECEIVED " + tmp.datetime.ms());
                return tmp;
            }

            return this.heap.get();
        }

        public long getLatencyEstimate()
        {
            if (USE_MERGE_SORT)
                return (long)this.exus.Take(100).Average(x => x.delay);
            else
                return (long)this.queues.Values.Select(x => x.exus.Take(100).Average(x => x.delay)).Average();
        }

        public EXU first()
        {
            if (USE_MERGE_SORT)
                return this.exus.First();
            else
                return this.queues.Values.Select(x => x.exus.First()).OrderBy(x => x.clientTS).FirstOrDefault();
        }

        public EXU last()
        {
            if (USE_MERGE_SORT)
                return this.exus[this.len - 1];
            else
                return this.queues.Values.Select(x => x.exus.Last()).OrderByDescending(x => x.clientTS).FirstOrDefault();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public EXU peek()
        {
            
            if (USE_MERGE_SORT)
                return this.pointer < this.len ? this.exus[this.pointer] : null;

            if (this.queLen == 1)
                return this.firstPad.exus[this.firstPad.index];

            if (this.queLen == 2)
                return this.dual.Peek();

            return this.heap.Peek();
        }

        public void Clear()
        {
            pointer = 0;
           
            foreach (var k in this.queues.Keys)
                this.queues[k].index = 0;

            if (this.heap != null)
                this.heap.Clear();

            if (this.dual != null)
                this.dual.Clear();
        }


        public void addAsset(Asset pAsset, List<EXU> pEXUS)
        {
            if (pEXUS.Count == 0)
                throw new Fail("Adding asset (" + pAsset.fqsymbol + ") without exus to lineup");

            this.remaining += pEXUS.Count;

            if (USE_MERGE_SORT)
            {
                if (pEXUS.Count == 0)
                    throw new Fail("Adding asset (" + pAsset.fqsymbol + ") without exus to lineup");
            
                this.len += pEXUS.Count;

                using (crono.start("LineUpSorting"))
                {
                    this.exus = Utils.mergeSort(this.exus, pEXUS);
                }
            }


            var pad = new pad() { index = 0, exus = pEXUS };
            this.queues.Add(pAsset.id, pad);          

            if (this.firstPad == null)
                this.firstPad = pad;
        }

        public void prepare()
        {
            Log.debug("LINEUP", "Lining up ("+ this.queues.Count + ") assets with total amount (" + this.len + ")");

            this.queLen = this.queues.Count();

            if (this.queues.Count <= 1)
            {
                this.heap = null;
                this.dual = null;
                return;
            }

            if (this.queues.Count == 2)
                this.dual = new FastDualMin(this);
            else
                this.heap = new FastMultiMin(this);
        }
    }
}
