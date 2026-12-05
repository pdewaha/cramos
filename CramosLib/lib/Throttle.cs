using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    class Throttle
    {

        private int interval;
        private DateTimeOffset? lastInvokation;

        public Throttle(int pMilliseconds)
        {
            this.interval = pMilliseconds;
        }

        public bool isFree()
        {
            var now = Cramos.Now();
            var result = this.lastInvokation.HasValue == false || ((now-this.lastInvokation.Value).TotalMilliseconds > this.interval);
            this.lastInvokation = now;

            return result;
        }
    }
}
