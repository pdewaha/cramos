using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public class SlidingAverage
    {
        public double sum;
        public double count;
        public double[] items;
        public int pointer;

        public SlidingAverage(int pDepth)
        {
            this.sum = 0;
            this.count = 0;
            this.items = new double[pDepth];
            this.pointer = -1;
        }

        public double add(double pItem)
        {/*
            if (pointer == -1)
                return pItem;

            if (count == items.Count())
                sum -= items[pointer+1%this.items];

            pointer = (pointer+1) % this.items.Length;
            */
            return 0;
        }
    }
}
