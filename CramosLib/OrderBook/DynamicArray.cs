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
    public class DynamicArray
    {
        private double[][] memory;
        private int slotsize;
        private int slotmask;
        private int slots;
        private int maxslot;
        private int shift;
        public int nonZeros;

        public DynamicArray()
        {
            this.shift = 22;
            this.slotsize = 1 << this.shift;
            this.slotmask = (this.slotsize - 1);
            this.slots = int.MaxValue / this.slotsize;
            this.memory = new double[this.slots][];

        }
        
        public double this[int i]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                var slot = i >> this.shift;// this.slotsize);

                if (this.memory[slot] == null)
                {
                    this.maxslot = Math.Max(slot, this.maxslot);
                    this.memory[slot] = new double[this.slotsize];
                }

                return this.memory[slot][i & this.slotmask];
            }


            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                var slot = i >> this.shift; // / this.slotsize);

                if (this.memory[slot] == null)
                {
                    this.maxslot = Math.Max(slot, this.maxslot);
                    this.memory[slot] = new double[this.slotsize];
                }
                
                var val = this.memory[slot][i & this.slotmask];

                if (val == 0 && value != 0)
                    nonZeros++;

                if (val != 0 && value == 0)
                    nonZeros--;

                this.memory[slot][i & this.slotmask] = value;
            }
        }         
        public int countNonZeros()
        {
            int z = 0;
            foreach (var item in this.memory)
                if (item != null)
                    z += item.Where(x => x != 0).Count();

            return z;
        }
        public int Length => (this.maxslot+1) * this.slotsize;        
    }
}
