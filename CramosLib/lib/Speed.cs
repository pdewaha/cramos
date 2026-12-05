using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Speed
    {
        DateTimeOffset? lastTS;
        long lastDatapoints;
        DateTimeOffset created;
        private SimpleMovingAverage sma;

        public Speed(int pSmoothing=4)
        {
            this.created = Cramos.Now();
            if (pSmoothing>0) 
                this.sma = new SimpleMovingAverage(pSmoothing);
        }

        public void reset()
        {
            lastTS = null;
            lastDatapoints = 0;
        }

        public void Start()
        {
            lastTS = Cramos.RealNow();
            lastDatapoints = 0;
        }

        public (double throughput, double elapsed, double totalelapsed)? getSpeed(long pProgressCounter, bool pSelfAccumulate=false)
        { 
            if (this.lastTS.HasValue == false) {
                this.lastTS = Cramos.RealNow();
                this.lastDatapoints = pProgressCounter;
                return null;
            }

            var delta = pSelfAccumulate ? pProgressCounter : (pProgressCounter - lastDatapoints);

            if (pSelfAccumulate)
                lastDatapoints += pProgressCounter;
            else
                lastDatapoints = pProgressCounter;


            var gap = Cramos.RealNow() - lastTS.Value;

            lastTS = Cramos.RealNow();

            var throughput = Math.Max(0d, (double)delta / (double)gap.TotalSeconds);
            var totalElapsed = (Cramos.Now() - this.created).TotalSeconds;
           
            return (this.sma!=null ? this.sma.Update((int)throughput) : throughput, gap.TotalSeconds, totalElapsed);
        }
    }
}
