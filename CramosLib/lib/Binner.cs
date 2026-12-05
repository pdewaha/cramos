using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    class Binner
    {

        private Dictionary<double, int> bins;
        private Dictionary<DateTimeOffset, int> dates;
        private double min, max, range, delta;
        
        public Binner(int pBins)
        {
            this.bins = new Dictionary<double, int>();
            this.dates = new Dictionary<DateTimeOffset, int>();

            for (var i = 0; i < pBins; i++)
                this.bins.Add(i, 0);
        }

        public void classify(IEnumerable<Label> pSeries)
        {
            this.min = pSeries.Min(x => x.calculateFitness());
            this.max = pSeries.Max(x => x.calculateFitness());
            this.range = max - min;
            this.delta = this.range / (double) this.bins.Count;

            foreach (var item in pSeries)
            {
                var fitness = item.calculateFitness();
                var index = Math.Floor(((fitness - min) / range)*(this.bins.Count()));

                var k = item.tag.Date;

                if (this.dates.ContainsKey(k))
                    this.dates[k]++;
                else
                    this.dates[k] = 1;

                this.bins[Math.Min(this.bins.Count-1,index)]++;
            }

        }

        public double evalThresholdFor(int pTargetVolume)
        {
            if (this.delta == 0) {
                Log.warning("BINNER", "Threshold determination impossible, no range");
                return double.NaN;
            }

            var totalItems = 0;
            var threshold = this.max;

            for (int j=0, i=this.bins.Count-1; i>=0; i--, j++)
            {
                totalItems+= this.bins[i];
                threshold -= this.delta;

                if (totalItems >= pTargetVolume)
                    return threshold + (j>0 ? this.delta: 0);                
            }

            return this.min;
        }
    }
}
