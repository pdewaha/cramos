using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{/*
    public class SpoolIndexedRingBuffer<T> : IndexedRingBuffer<T>, IBuffer<T>
    {
        private int? ptr;
        private int items;

        public SpoolIndexedRingBuffer(int pSize, List<T> pPayload = null, bool pIndexing=true) : base(pSize, pPayload, pIndexing)
        {
            this.items = pPayload!=null ? pPayload.Count : 0;   
        }

        public override void Clear()
        {
            base.Clear();
            ptr = 0;
        }

        public T getLast()
        {
            return base[0];
        }

        public T evaluate(int i)
        {
            if (ptr >= items)
                return default(T);

            return (T) this.getByEnding(ptr ?? 0); // base.evaluate(i + (ptr ?? 0));
        }

        public override void Add(T item)
        {            
            base.Add(item);
            this.items++;
        }

  
        public void incFollowIndex(int pAmount = 1)
        {
            ptr += pAmount;
        }

        public void initSpoolIndex()
        {
            ptr = 0;
        }
    }*/
}
