using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;

namespace Cramos 
{

    public class MLSubDataSetSeries : MLDataSet
    {       
        private bool positive;
        private long _count, _start, _stop;
        IFeatureDataSet ds;
        

        public MLSubDataSetSeries(IFeatureDataSet pDS, string[] pNames, string[] pClasses, double pRatio, bool pPositive) : base (pDS, pNames, pClasses)
        {
            this.ds = pDS;

            positive = pPositive;
         
            var firstSize = (long) Math.Floor(this.ds.Count* pRatio);

            if (pPositive)
            {
                _count = firstSize;
                _start = 0;
                _stop = _count-1;
                
            } else
            {
                _count = this.ds.Count - firstSize;
                _start = firstSize;
                _stop = this.ds.Count - 1;
            }

        }

        public override long Count => this._count;


        public override ref DataPoint this[long pPointer]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (pPointer >= _stop)
                    throw new OutOfRangeError("Virtual dataset bounds breached");

                return ref this.ds[_start+pPointer];
            }
        }

    }
}
