using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public class FastQueue<T> where T: class
    {
        private T[] values;
        private int head, tail;
        private int cap;
        private int co;

        public FastQueue(int pSize)
        {
            values = new T[pSize];
            head = -1;
            tail = 0;
            cap = pSize;
            co = 0;
        }

        public int getRemainingSpace()
        {
            return this.cap - this.co;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Peek()
        {
            return values[tail];
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Second()
        {
            if (co == 0)
                return null;

            return values[(tail+1) % cap];
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T dequeue() {
            try
            {

              //  Log.console("DEQ " + (values[tail] as Update).id);
                return values[tail];
                
            }
            finally
            {
                tail = (tail + 1) % this.cap;
                co--;
            }             
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void enqueue(T pT)
        {
        //    Log.console("EQ " + (pT as Update).id);

            if (co++ > this.cap)
                throw new Exception("Buffer overflow");
            
            head = (head+1) % cap;
            this.values[head] = pT;
            //co = Math.Min(co+1, this.cap);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Count()
        {
            return co;
        }
    }
}
