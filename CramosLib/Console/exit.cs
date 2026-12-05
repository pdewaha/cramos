using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class exit : Command
    {
        private Logger logger => this.cramos.mod<Logger>();

        public override void help()
        {
            Log.console("exit");
        }

        async public Task<bool> main()
        {

            this.cramos.exit(Exit.CODES.OK);

            return true;
        }
    }
}
