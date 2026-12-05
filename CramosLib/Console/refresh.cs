using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class refresh : Command
    {

        public override void help()
        {
            Log.console("refresh [auto on|off]");
        }

        async public Task<bool> main()
        {

            this.cramos.manualMarketRefresh();

            return true;
        }

        async public Task<bool> auto(string pEnabled)
        {
            this.cramos.setAutomatedMarketRefresh(pEnabled.matchYes());

            return true;
        }


    }
}
