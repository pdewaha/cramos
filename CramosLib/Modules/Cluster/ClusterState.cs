using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class ClusterState
    {
        public DateTimeOffset timestamp;
        public Cramos.ENV env;
        public long nodes;
        public long memused;
        public double datapointsdps;
        public double messagesdps;
       
    }
}
