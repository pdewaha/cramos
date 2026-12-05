using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    abstract public class ShellPostProcessor : IPostProcessor
    {
    
        protected Fabric.Pad pad;

        public ShellPostProcessor(Fabric.Pad pP) 
        { 
            this.pad = pP;
        }

        protected bool execute(string pCommand, params string[] args)
        {

        /*    if (File.Exists(pCommand) == false)
                throw new Exception("Command ("+pCommand+") not found");*/

            if (Cramos.isVisualStudio())
            {
                Log.info("PROCESSOR", "In visual studio, faking simulation of ("+pCommand+")");
                return true;
            }

            var process = CmdLine.startProcessWithOutput (pCommand, new List<string>(args), x=>Log.console(x), x=>Log.console(x), false);
            process.WaitForExit();

            return process.ExitCode == 0;


        } 

        abstract public bool Process();        
    }
}
