using CryptoExchange.Net;
using Microsoft.ML.Trainers.FastTree;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class FastDualMin
    {       
        private LineUp lineUp;

        private LineUp.pad first;
        private LineUp.pad second;
        private int firstLen;
        private int secondLen;

        public FastDualMin(LineUp pLineUp) 
        {
            this.lineUp = pLineUp;

            this.first = pLineUp.queues.Values.First();
            this.second = pLineUp.queues.Values.Skip(1).First();

            this.firstLen = this.first.exus.Count();
            this.secondLen = this.second.exus.Count();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public EXU get()
        {
            if (this.firstLen > this.first.index && this.secondLen > this.second.index)
            {
           //     Log.console(this.first.exus[this.first.index].getArrivalTime().ms() + " second " + this.second.exus[this.second.index].getArrivalTime().ms());
                if (this.first.exus[this.first.index].clientTS <= this.second.exus[this.second.index].clientTS)               
                    return  this.first.exus[this.first.index++];                
                else
                    return this.second.exus[this.second.index++];                
            }

            if (this.firstLen <= this.first.index)
                return (this.secondLen <= this.second.index) ? null : this.second.exus[this.second.index++];

            if (this.secondLen <= this.second.index)
                return (this.firstLen <= this.first.index) ? null : this.first.exus[this.first.index++];

            return null;
        }
 

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public EXU Peek() 
        {
            if (this.firstLen > this.first.index && this.secondLen > this.second.index)
            {
                //     Log.console(this.first.exus[this.first.index].getArrivalTime().ms() + " second " + this.second.exus[this.second.index].getArrivalTime().ms());
                if (this.first.exus[this.first.index].clientTS <= this.second.exus[this.second.index].clientTS)
                    return this.first.exus[this.first.index];
                else
                    return this.second.exus[this.second.index];
            }

            if (this.firstLen <= this.first.index)
                return (this.secondLen <= this.second.index) ? null : this.second.exus[this.second.index];

            if (this.secondLen <= this.second.index)
                return (this.firstLen <= this.first.index) ? null : this.first.exus[this.first.index];

            return null;
        }

        public void Clear()
        {
            this.first.index = 0;
            this.second.index = 0;
        }
 
    }
}
