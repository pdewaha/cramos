using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class SimpleMovingAverage
    {
        private readonly long _k;
        private readonly long[] _values;

        private long _index = 0;
        private long _sum = 0;

        public SimpleMovingAverage(int k)
        {
            if (k <= 0) throw new ArgumentOutOfRangeException(nameof(k), "Must be greater than 0");

            _k = k;
            _values = new long[k];
        }

        public double Update(long nextInput)
        {
            
            // calculate the new sum
            _sum = _sum - _values[_index] + nextInput;

            // overwrite the old value with the new one
            _values[_index] = nextInput;

            // increment the index (wrapping back to 0)
            _index = (_index + 1) % _k;

            // calculate the average
            var result = ((double)_sum) / _k;
            /*
            if (nextInput != 0)

                Log.console("SMA SMoothing, value " + nextInput + " vs res" + result);
            */
            return result;
        }
    }
}
