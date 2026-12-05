using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class LimitedLineBuffer
    {

        private List<string> history;
        private int height;

        public LimitedLineBuffer(int pHeight)
        {
            this.history = new List<string>();
            this.height = pHeight;
        }

        public void setDepth(int pHeight)
        {
            this.height = pHeight;
        }

        public string clear()
        {
            this.history.Clear();
            return "";
        }
        public int getDepth()
        {
            return this.history.Count();
        }

        private string compile()
        {

            this.history = this.history.TakeLast(this.height).ToList();

            return String.Join("\n", this.history)+"\n";
        }

        public string Write(string pM, bool pNewLine)
        {
            foreach (var m in pM.Trim('\n').Split("\n"))
            {
               // if (this.history.Count() == 0)
                    this.history.Add(m);
        /*        else
                    this.history[this.history.Count() - 1] += m;*/

         
            }
          /*  if (pNewLine)
                this.history.Add("");*/

            return this.compile();
        }

    }
}
