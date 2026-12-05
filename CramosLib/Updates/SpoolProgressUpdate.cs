using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class SpoolProgressUpdate : Update 
    {
        public DateTimeOffset start, stop;
        public double progress;
        //public long datapoints;

        public SpoolProgressUpdate() : base()
        {

        }

        public SpoolProgressUpdate(DateTimeOffset pStart, DateTimeOffset pStop, double pProgress/*, long pDatapoints=0*/) : base(Cramos.RealNow())
        {
            this.progress = pProgress;
            this.start = pStart;
            this.stop = pStop;
          //  this.datapoints = pDatapoints;
        }

    }
}
