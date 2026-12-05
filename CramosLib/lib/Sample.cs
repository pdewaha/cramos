using MemoryPack;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    [MemoryPackable]
    public partial class Sample<T>
    {
        public T sample;
        public long ts;

        [MemoryPackConstructor]
        public Sample()
        {

        }

        public Sample(long pTS, T pSample)
        {
            this.sample = pSample;
            this.ts = pTS;
        }
    }
}
