using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public interface IBuffer<T> : IEnumerable<T>/*, IEnumerator<T> */
    {
        public int Count();
        public object get(int pIndex);
        public T this[int i] { get; }
    //    public object getByEnding(int pIndex);

        public void Add(T item);
        public void Clear();
        public T getByID(long pID);
        public void incFollowIndex(int pAmount=1);
        public void initSpoolIndex(int pStartIndex);
        public void adjustSize(int pDepth);

    }
}
