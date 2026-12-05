using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{/*
    public class TimeIndexer
    {
        protected Candles.RES[] keys;
        protected bool localIndexTracking;
        public Dictionary<Candles.RES, long> map;

        public TimeIndexer()
        {            
            this.keys = Candles.getResolutions().ToArray();                 
            this.map = new Dictionary<Candles.RES, long>();

            for (int i = 0; i < this.keys.Length; i++)            
                this.map.Add(keys[i], 0);            
        }

        public void reset()
        {
            foreach (var key in this.keys)
                this.map[key] = 0;
        }


        public void setTo(DateTimeOffset pTS)
        {       
            for (int i =0;i<this.keys.Length;i++)
            {
                var timeindex = Utils.getIndex(pTS, this.keys[i]);

                if (this.map[this.keys[i]] == timeindex)
                    break;

                this.map[this.keys[i]] = timeindex;
            }            
        }
    }
    */
}
