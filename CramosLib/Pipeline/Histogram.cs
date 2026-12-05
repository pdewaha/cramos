using CsvHelper.Configuration.Attributes;
using Microsoft.ML.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Histogram
    {

        public const long HISTOGRAMM_CUTOFF = 444;
        public const long LABEL_PRECISION = 2;
        
        private bool hasNaN;
        public RunningStats stats { get; set; }
        public Dictionary<double, long> histogram { get; set; }

        public Histogram() 
        {
            this.hasNaN = false;
            this.stats = new RunningStats();
            this.histogram = new Dictionary<double, long>();        
        }

        public void push(double d)
        {
            

            if (double.IsNaN(d))
            {
                this.hasNaN = true;
                return;
            }

            this.stats.Push(d);

            var l = Math.Round(d, 2, MidpointRounding.AwayFromZero);

            if (this.histogram != null && this.histogram.Count() > HISTOGRAMM_CUTOFF)
                this.histogram = null;

            if (this.histogram == null)
                return;

            if (this.histogram.ContainsKey(l))
                this.histogram[l]++;
            else
                this.histogram.Add(l, 1);
        }

        public List<string> getCategories()
        {

            var r = new List<string>();

            if (this.histogram==null)
                return r;

            r = this.histogram.Keys.Select(x=>x.ToString()).ToList();


            if (this.hasNaN)
                r.Add("NaN");

            return r;
        }

        public long Count()=> (this.histogram!=null ? this.histogram.Count() + (this.hasNaN ? 1 :0): -1);

        public long Average(double pExcludeClass) => (long) this.histogram.Where(x=>x.Key!=pExcludeClass).Select(x=>x.Value).Average();

        public double getDominantClass() => this.histogram.OrderBy(x=>x.Value).Last().Key;
        public long getClassCount(double c) => this.histogram[c];

        public double domClassRatio()
        {
            var domCount = (double)this.getClassCount(this.getDominantClass());
            var total = (double)this.Total;

            return ((double)domCount / (double)total);
        }
        public bool isUnbalanced(double pThreshold) => this.domClassRatio() > pThreshold;


        private long Total => this.histogram.Values.Sum();

        public void showDistributionGraph()
        {
            if (this.histogram == null)
                return;

            var max = (double)this.histogram.Values.Max();
            int ignored = 0;
            var total = (double) this.Total;
            foreach (var item in this.histogram.OrderByDescending(x => x.Key))
            {
                var dashes = (item.Value.ToString()).PadRight(10) + "  ".PadRight((int)(((double)item.Value / (double)max) * 70), '#');

                if (this.histogram.Values.Count<20 || (item.Value <= 0.01 * max)==false)
                    Log.info("ML", item.Key.ToString().PadRight(8) + dashes);
                else
                    ignored++;
            }


            Log.info("ML", "Total # "+total+" "+ (ignored > 0 ? ", (ignored "+ignored+" rows)" : "")+" Dominant Class Representation ("+this.domClassRatio().Percent(2)+")");
        }
    }
}
