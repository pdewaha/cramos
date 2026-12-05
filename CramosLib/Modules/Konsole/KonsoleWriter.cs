using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    class KonsoleWriter : TextWriter
    {    
        public KonsoleWriter(Cramos pCramos, Konsole pKonsole) : base()
        {
            // System.Console.SetOut(this);
        }

        public override void Write(char value)
        {
            //textbox.Text += value;
        }

        public override void Write(string value)
        {
            //textbox.Text += value;
        }

        public override Encoding Encoding
        {
            get { return Encoding.ASCII; }
        }
    }
}
