using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    
    abstract public class PerformanceReport
    {
        [ExplicitKey]
        public long id { get; set; }

        public DateTimeOffset created { get; set; }
        public long longs { get; set; }
        public long shorts { get; set; }


        //public double accountsize { get; set; }
        public decimal? buyholdentryprice { get; set; }
        public decimal? buyholdexitprice { get; set; }
        public decimal? buyholdpnl { get; set; }
        public decimal? maxloss { get; set; }
        public decimal? maxprofit { get; set; }
        public decimal maxcost { get; set; }
        public decimal maxdrawdown { get; set; }
        public decimal pnl { get; set; }
        public decimal unrealized { get; set; }
        public decimal savings { get; set; }
        public decimal leverage { get; set; }

        public long positions { get; set; }
        public long takeprofits { get; set; }
        public long stoplosses { get; set; }
        public decimal fees { get; set; }
        /*
        public decimal? opentimemax { get; set; }
        public decimal? opentimeaverage { get; set; }
        */
        public DateTimeOffset start { get; set; }
        public DateTimeOffset? stop { get; set; }
        public decimal coverage { get; set; }
        public decimal? duration { get; set; }
        public decimal gain { get; set; }
        public decimal apy { get; set; }
        public decimal netgain { get; set; }
        public decimal netpnl { get; set; }
        public decimal netapy { get; set; }

        

        public void log(string pTitle)
        {
            Log.info("ANALYSIS", "### Performance Analysis for run ("+this.id+"|"+ pTitle + ") ##################################################################################################");
            Log.info("ANALYSIS", "Duration ("+duration.R()+") days\tStarted on (" + start.R() + ")\tStop (" + stop.R() + ")");
            Log.info("ANALYSIS", "Positions (" + this.positions.R() + ")\tLongs(" + this.longs.R() + ")\tShorts(" + this.shorts.R() + ")");            
    //        Log.info("ANALYSIS", "Average open time (" + this.opentimeaverage.R() + ")\tmax opentime (" + this.opentimemax.R() + ")");
            Log.info("ANALYSIS", "Max loss (" + this.maxloss.R() + ")\tMax profit (" + this.maxprofit.R() + ")\t");
            Log.info("ANALYSIS", "PNL ("+this.pnl.R()+")\tNET PNL(" + (this.netpnl).R() + ")\tFees (" + this.fees.R() + ")\tSavings ("+this.savings+")");
            Log.info("ANALYSIS", "Net Gain (" + this.netgain.Percent() + ")\t NetAPY (" + this.netapy.Percent() + ")");
            Log.info("ANALYSIS", "B&H PNL (" + this.buyholdpnl.Percent() + ")\tEntry price (" + this.buyholdentryprice.R() + ")\tExit price (" + this.buyholdexitprice.R() + ")");
            Log.info("ANALYSIS", "TakeProfits (" + this.takeprofits.R() + ")\tStoploss(" + this.stoplosses.R() + ")");
            Log.info("ANALYSIS", "##############################################################################################################");
        }

        public virtual void fillMatrix(Matrix pM)
        {
            //pM.add("Asset", "*");
            pM.add("ID", this.id.ToString(), 10);            
            pM.add("Net PNL", this.netpnl.R(2));            
            pM.add("Net Gain", this.netgain.R(2));
            pM.add("Net APY", this.netapy.R(2));
            pM.add("PNL", this.pnl.R(2));
            pM.add("FEES", this.fees.R(2));
            pM.add("Savings", this.savings.R(2));
            pM.add("B&H PNL", this.buyholdpnl.R(2));
            pM.add("Duration", this.duration.R(0));
            pM.add("Max Loss", this.maxloss.R(2));
            pM.add("Max profit", this.maxprofit.R(2));
            pM.add("Max DrawDown", this.maxdrawdown.R(3));
            pM.add("Unrealized", this.unrealized.R(2));
            pM.add("Longs", this.longs.R());
            pM.add("Shorts", this.shorts.R());
            
            /*  pM.add("Avg Open", this.opentimeaverage.R());
              pM.add("Max Open", this.opentimemax.R());*/

        }     
    }
}
