using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{

    public class MLSubDataSetShuffled : MLDataSet
    {
        private long skip;
        
        private bool positive;
        private long _count;
        IFeatureDataSet ds;
        

        public MLSubDataSetShuffled(IFeatureDataSet pDS, string[] pNames, string[] pClasses, double pRatio, bool pPositive) : base (pDS, pNames, pClasses)
        {
            this.ds = pDS;
            skip = (long)((double)1 / (1-pRatio));
            positive = pPositive;

            var tmp = (long)((double)this.ds.Count / (double)this.skip);

            _count = pPositive ? tmp : this.ds.Count - 1 - tmp;
        }

        public override long Count => this._count;


        public override ref DataPoint this[long pPointer]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                var pointer = pPointer;

                long idx = 0;
                if (this.positive)
                    idx = pointer * this.skip;
                else 
                    idx = 1+pointer + (long) Math.Floor(pointer /((double) this.skip-1d));
                


                return ref this.ds[idx];
            }
        }

    }
}
