using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{

    public class BotUpdate : Update, ifSpoolable
    {
        public enum TYPE { OPENSHORTAT, OPENSHORT, CLOSESHORT, CLOSESHORTAT, OPENLONG, CLOSELONG, EXIT, STOPLOSS, MSTOPLOSS, TAKEPROFIT, LOG, WLONG, WSHORT, RESET, DEBUG, OPENLONGAT, CLOSELONGAT};


        public int type;
        public Params parms;
        public BotUpdate() : base()
        {

        }

        public BotUpdate(TYPE pType, Params pParms=null) : base(Cramos.RealNow())
        {
            this.type = (int) pType;
            this.parms = pParms;
        }
    }
}
