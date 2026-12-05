using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class mute : Command
    {
        public override void help()
        {
            Log.console("mute on|off");
        }

        async public Task<bool> main(string pEnabled="y")
        {
            this.cramos.setMute(pEnabled.matchYes());

            return true;
        }
         
    }
}
