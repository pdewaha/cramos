using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class PlanUpdate : Update, ifSpoolable
    {
        public long planID;
        public Plan.STATE planState;
        public string message;
        public long elapsed;
        public double datapoints;
        public string plantype;

        public PlanUpdate() : base ()
        {

        }

        public PlanUpdate(DateTimeOffset pTS, long pID, Plan.STATE pState, string pPlantype, long pElapsed,double pDataPoints, string pMessage) : base (pTS)
        {
            planID = pID;
            planState = pState;
            message = pMessage;
            datapoints = pDataPoints;
            elapsed = pElapsed;
            plantype = pPlantype;
        }

        public double getDPS()
        {
            return (this.elapsed == 0) ? 0 : this.datapoints / this.elapsed;
        }

        public override string ToString()
        {
            if (this.planState==Plan.STATE.FAILED)
                return "Error on plan (" + this.planID + ") with state (" + this.planState.ToString() + ") and error (" + (this.message??"empty") + ")";

            if (this.planState == Plan.STATE.STOPPED)
                return "(" + this.plantype + ":" + this.planID + ") [STOPPED] after (" + Utils.TimeSpanToLiteral(new TimeSpan(0, 0, (int)this.elapsed)) + ") in state (" + this.planState.ToString() + ") with (" + this.getDPS().R(0) + ") dp/s over (" + this.datapoints.R(0) + ") datapoints total\n" + (this.message ?? "");

            return "Plan ("+this.plantype+ ":" + this.planID + ") ended after ("+Utils.TimeToPretty(new TimeSpan(0,0, (int)this.elapsed))+") in state (" + this.planState.ToString() + ") with ("+this.getDPS().R(0)+") dp/s over ("+this.datapoints.R(0)+") datapoints total\n"+(this.message ??"");
        }

    }
}
