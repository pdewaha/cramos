using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class clear : Command
    {
        async public Task<bool> main()
        {

            this.mod<Konsole>().clearConsole();

            //System.Console.Clear();
            return true;
        }
    }
}
