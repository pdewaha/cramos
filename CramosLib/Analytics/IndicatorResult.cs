using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public partial class IndicatorResult
    {
        private tinet.indicator indicator;
        private double size;
        double[] options;

        public int hash => (int)(indicator.GetHashCode() + size + options.Sum(x => x));


        public IndicatorResult(tinet.indicator pIndicator, int pSize, double[] pOption)
        {
            this.indicator = pIndicator;
            this.size = pSize;
            this.options = pOption;            
        }
       
    }
}
