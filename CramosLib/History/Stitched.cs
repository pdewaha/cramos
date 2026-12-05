using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Framework.History
{
    public class Stitched
    {
        public Bars daily;
        public Stitched()
        {
            this.daily = new Bars(new Bars.TimeStrategy(86400), false);
        }             
    }
}
