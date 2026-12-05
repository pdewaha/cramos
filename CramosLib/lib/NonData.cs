using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class NonData : Exception
    {
        public NonData(string pMessage) : base(pMessage)
        {
        }
    }
}
