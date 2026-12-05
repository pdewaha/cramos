using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public partial class ResultSet<T>
    {
        protected T[] buffer;
        public int Length;

        public ResultSet(T[] pBuffer)
        {
            this.buffer = pBuffer;
            this.Length = pBuffer?.Length ?? 0;
        }

        public ResultSet(T[] pBuffer,  int pLength)
        {
            this.buffer = pBuffer;            
            this.Length = pLength;
        }
     

        public T Current() 
        {
            if (this.buffer.Count() < 1)
                throw new NonData("ResultSet::Current with empty buffer");

            return this.buffer[this.Length - 1];
        }

        public T this[int i]
        {
            get
            {
                return this.buffer[i];
            }
        }
    }      
}
