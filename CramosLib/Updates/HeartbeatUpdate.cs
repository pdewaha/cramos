using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class HeartbeatUpdate : Update, ifSpoolable
    {
     
        public long runid { get; set; }
        public long[] workitems { get; set; }
        public string account { get; set; } 

        public HeartbeatUpdate() : base()
        {

        }

        public HeartbeatUpdate(long id, long[] pWorkitems, string account) : base(Cramos.RealNow())
        {
            this.runid = id;
            this.workitems = pWorkitems;
            this.account = account;
        }
    }
}
