using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Cramos
{
    public class TimeFilter
    {
        private Dictionary<long, long> filter;
        private long lastHour;
        private double threshold;
        private double average;

        public TimeFilter(double pThreshold)
        {
            this.filter = new Dictionary<long, long>();
            this.threshold = pThreshold;
        }

        public void Clear()
        {
            this.filter.Clear();
        }

        public void add(DateTimeOffset pTS)
        {
            var lastHour = Utils.roundToHour(pTS).ToFileTime();

            if (this.filter.ContainsKey(lastHour))
            {
                this.filter[lastHour] = this.filter[lastHour] + 1;

                return;
            }
            
            this.average = this.filter.Count()==0 ? 1 : this.filter.Values.Average();
            this.filter[lastHour] =  1;
        }
        public double getOvershoot()
        {
            return this.average - this.threshold;
        }

        public bool isOverheating()
        {
            if (this.filter.Count == 0)
                return false;

            return this.average > this.threshold;
        }
    }
}
