using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{/*
    public class InMemory<T> where T : Trade
    {
        Cramos cramos;
        List<T> heap;
        public DateTimeOffset? start;
        public DateTimeOffset? stop;

        public InMemory(Cramos pCramos)
        {
            cramos = pCramos;
            heap = new List<T>();
        }

        public void add(T pDataPoint)
        {
            if (start.HasValue == false)
                start = pDataPoint.datetime;

            if (stop.HasValue == false || stop.Value < pDataPoint.datetime)
                stop = pDataPoint.datetime;

            heap.Add(pDataPoint);
        }

        public T get(int pIndex)
        {
            return this.getSize() > pIndex ? this.heap[pIndex] : null ;
        }

        public int getSize()
        {
            return this.heap.Count;
        }
    }*/
}
