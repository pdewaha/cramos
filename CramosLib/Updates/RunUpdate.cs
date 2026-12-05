using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class RunUpdate : Update, ifSpoolable
    {

        public enum STATE { STARTED, UPDATE, FINISHED, FAILED };

        public int state;
        public Run run;

        public RunUpdate() : base ()
        {

        }

        public RunUpdate(STATE pState, Run pRun) : base (Cramos.RealNow())
        {
            this.run = pRun;
            this.state = (int)pState;
        }

        public STATE getState()
        {
            return (STATE) state;
        }

        // helps to identify spawner, if it his spawn
        public long? getMagicCookie()
        {
            return this.run?.context?.magicCookie;
        }

        public double getProgress()
        {
            return this.run.progress;
        }

        public long getDatapoints()
        {
            return this.run.datapoints;
        }

        public bool isFinished() 
        {
            return this.getState() == STATE.FINISHED || this.getState() == STATE.FAILED;
        }
    }
}
