using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Cramos;
using static Cramos.SimExchange;

namespace Cramos 
{
    public class ResizedArray
    {
        private double[] upper, lower;
        private int slotsize;
        private int slots;
        private int maxslot;        
        private int pivot;

        public ResizedArray()
        {
            this.slotsize = 1048576;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private int index(int i)
        {
            if (this.upper==null || this.lower==null)
            {
                this.pivot = i;
                this.upper = new double[this.slotsize];
                this.lower = new double[this.slotsize];
            }
            else
            if (i < this.pivot && (this.pivot-i) >= this.lower.Length)
            {
                Array.Resize(ref this.lower, this.lower.Length * 2);
            }
            else
            if (i > this.pivot && (i - this.pivot) >= this.upper.Length)
            {
                Array.Resize(ref this.upper, this.upper.Length * 2);
            }

            return i - this.pivot;
        }

        public double this[int i]
        {
            get
            {
                var idx = this.index(i);
                
                return idx>=0 ? this.upper[idx] : this.lower[Math.Abs(idx)];
            }

            set
            {
                var idx = this.index(i);

                if (idx >= 0)
                    this.upper[idx] = value;
                else
                    this.lower[Math.Abs(idx)] = value;

            }
        }

        public int Length => this.upper.Length+this.lower.Length;
    }
}
