using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class BroadcastUpdate : Update, ifSpoolable
    {

        public string message { get; set; } 

        public BroadcastUpdate() : base()
        {

        }

        public BroadcastUpdate(DateTimeOffset pTS, string pMessage) : base(pTS)
        {
            message = pMessage;
        }
    }
}
