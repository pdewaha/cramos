using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class PlanKillRequest : Update, ifSpoolable
    {
        public long planID;

        public PlanKillRequest() : base ()
        {

        }

        public PlanKillRequest(DateTimeOffset pTS, long pID) : base (pTS)
        {
            planID = pID;           
        }

    }
}
