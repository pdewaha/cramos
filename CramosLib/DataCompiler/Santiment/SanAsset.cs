using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class SanAsset
    {
        public long asset { get; set; }
        public DateTimeOffset date { get; set; }
        public double[] daily { get; set; }
        public double[] hourly { get; set; }
    }
}
