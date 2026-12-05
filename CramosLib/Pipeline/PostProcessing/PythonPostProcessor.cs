using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    abstract public class PythonPostProcessor : ShellPostProcessor
    {
    
        protected Fabric.Pad pad;

        public PythonPostProcessor(Fabric.Pad pP) : base(pP) 
        { 
            this.pad = pP;
        }

        protected bool execute(string script, params string[] args)
        {

            var python = Cramos.get().mod<Storage>().getLocationFor("scripts", "venv/bin/python3");
            var command = Cramos.get().mod<Storage>().getLocationFor("scripts", "candles.py");


            if (File.Exists(python) == false)
                throw new Exception("File ("+ python + ") not found for execution");

            if (File.Exists(command) == false)
                throw new Exception("File ("+ command + ") not found for execution");

            return base.execute(python+" "+command, args);
        } 

    
    }
}
