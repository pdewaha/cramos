using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class TradeIntegrator
    {
        public double[] heap;

        public TradeIntegrator(int pSize)
        {
            this.heap = new double[pSize];
        }


        public void add(Features.Metric pMetric, double pValue)
        {
            this.heap[(int)pMetric] += pValue;
        }

        public double?[] getAndReset()
        {
            double?[] result = new double?[this.heap.Length];

            for (var i = 0; i < this.heap.Length;i++)
                result[i] = this.heap[i];

            this.heap.Zero();

            return result;
        }

        public void reset()
        {
            this.heap.Zero();
        }
    }
}
