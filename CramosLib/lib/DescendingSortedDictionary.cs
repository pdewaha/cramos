using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    class DescendingComparer<T> : IComparer<T> where T : IComparable<T>
    {
        public int Compare(T x, T y)
        {
            return y.CompareTo(x);
        }
    }


    public class DescendingSortedDictionary<T1, T2> : SortedDictionary<T1, T2> where T1 : IComparable<T1>
    {
        public DescendingSortedDictionary() : base (new DescendingComparer<T1>())
        {

        }

        public DescendingSortedDictionary(Dictionary<T1,T2> pDict) : base(pDict, new DescendingComparer<T1>())
        {

        }
    }
}
