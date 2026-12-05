using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class SuspendTradingUpdate : Update, ifSpoolable
    {

        //public long? asset;
  
        public string reason;
        public int duration;
        public SuspendTradingUpdate() : base()
        {

        }

        public SuspendTradingUpdate(long? pAsset, string pReason, int pDuration) : base(Cramos.Now())
        {
            this.asset = pAsset;
            this.reason = pReason;
            this.duration = pDuration;
        }


    }
}
