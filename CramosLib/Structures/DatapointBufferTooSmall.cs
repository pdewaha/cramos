using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class DatapointBufferTooSmall : Exception
    {
        public DatapointBufferTooSmall(string pMessage) : base(pMessage)
        {

        }
    }
}
