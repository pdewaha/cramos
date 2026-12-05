using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Fail : Exception
    {
        public Fail(string pMessage) : base(pMessage)
        {
        }
    }
}
