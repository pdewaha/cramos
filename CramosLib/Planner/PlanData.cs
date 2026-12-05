using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Cramos
{
    [Dapper.Contrib.Extensions.Table("Plan")]
    public class PlanData
    {

        [Key]
        public long id { get; set; }
        public string tag { get; set; }
        public int state { get; set; }
        public string label { get; set; }
        public string server { get; set; }
        public long? master { get; set; }

        public long? next { get; set;  }
        public DateTimeOffset created { get; set; }
        public DateTimeOffset updated { get; set; }
        public DateTimeOffset? finished { get; set; }
        
        public string[] workitems { get; set; }
        public double size { get; set; }
        public double datapoints { get; set; }
        public double progress { get; set; }
        public Params context { get; set; }
        public Conclusion result { get; set; }


        /*   public bool isFinished()
           {
               return this.workitems == null || this.progress == this.workitems.Length;
           }*/

        public double getDPS()
        {
            var laps = (double)this.getElapsed().TotalSeconds;

            return laps== 0 ? 0 : this.datapoints / laps;
        }

        public TimeSpan getElapsed()
        {
            return (Cramos.RealNow() - this.created);
        }

        public TimeSpan getETA()
        {
            return new TimeSpan(0,0, (int) (getElapsed().TotalSeconds * ((1d / this.progress) - 1d)));
        }
    }
}
