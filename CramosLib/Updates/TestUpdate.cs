using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    public class TestUpdate : Update, ifSpoolable
    {

        public int delay;
        public string name;

        public TestUpdate() : base ()
        {
        }

        public TestUpdate(string pN, int pDelay) : base (Cramos.RealNow())
        {
            this.name = pN;
            this.delay = pDelay;
        }

    }
}
