using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class StringHistogram
    {
        private Dictionary<string,int> data;
        private string title;

        public StringHistogram(string pTitle)
        {
            data = new();
            title = pTitle;
        }

        public void push(string What, int pCount=1)
        {
            if (data.ContainsKey(What))
                data[What] += 1;
            else
                data[What] = 1;
        }

        public void print()
        {
            Log.console("\n"+this.title+" Distribution");
            foreach (var i in data.OrderBy(x=>x.Key))
                Log.console(i.Key + ": " + i.Value);
        }
    }
}
