using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class CandlePostProcessor : PythonPostProcessor
    {
        public CandlePostProcessor(Fabric.Pad pP) : base(pP)
        {
        }

        public override bool Process()
        {   
            if (this.pad.csvfile == null)
                throw new Exception("Couldn't find CSV file ("+(this.pad.csvfile ?? "null")+")");
          

            List<string> args = new List<string>() { "--file=" + this.pad.csvfile };

            var features = this.pad.dataset.names;
            if (features.Count() > 0)
            {
                args.Add("--features="+string.Join(',', features)+"");
            }

            return this.execute("candles.py", args.ToArray());
        }
    }
}
