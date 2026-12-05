using Cramos;
using CryptoExchange.Net;
using MathNet.Numerics.Statistics;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

using static Cramos.Feed;

namespace Cramos
{
    public class Metrics
    {

        public IndexedRegistry<MicroMetric> register;

        public Metrics()
        {

            this.register = new(Settings.PREALLOCATED_MICROMETRICS, Settings.EXU_TYPES_COUNT);

            foreach (var klass in Utils.getClassesFor<MicroMetric>())
            {
                if (klass.IsAbstract)
                    continue;

                var instance = Utils.getInstance<MicroMetric>(klass.Name);
                instance.init(null);
                this.register.Register((int)instance.id, instance);
            }
 
            this.setFeeds();
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public MicroMetric get(MicroMetric.ID pID) => this.register.Get((int)pID);

        public ReadOnlySpan<MicroMetric> GetForType(EXU.TYPE pType) => this.register.GetBucket(EXU.typeToIndex(pType));

        public void wakeup()
        {
            this.prepareBuckets();
        }

        public void enableFeeds(EXU.TYPE feedType)
        {
            var feeds = Utils.getActiveFlags<EXU.TYPE>(Feed.ALL);
            foreach (var f in feeds)
                foreach (var item in this.register.ActiveItems)
                    if (item.feeds.HasFlag(f) || item.feeds == Feed.ALL)
                        item.enabled = true;
                    
        }
           
        private void prepareBuckets()
        {
            this.register.resetBuckets();
            var feeds = Utils.getActiveFlags<EXU.TYPE>(Feed.ALL);

            foreach (var f in feeds)
                foreach (var item in this.register.ActiveItems)
                    if (item.feeds.HasFlag(f) || item.feeds == Feed.ALL)
                            this.register.PutInBucket(item, EXU.typeToIndex(f));               
        }

        public void setFeeds()
        {

            var feeds = Utils.getActiveFlags<EXU.TYPE>(Feed.ALL);

            Log.debug("METRICS", "Metrics, configured with feed (" + feeds.Select(x => x.ToString()).limit(99) + ")");
            
            var typesCount = Enum.GetValues(typeof(EXU.TYPE)).Length;  

            foreach (var item in this.register.ActiveItems) 
            {
                item.enabled = false;
                item.Count = 0;
                item.Statsed = 0;
            } 

            this.prepareBuckets();
        }          

        public void dump()
        {
            var items = this.register.ActiveItems;

            foreach (var item in items)
            {
                var s = item.stat1000;
                Log.console("Dump of metric [" + ((MicroMetric.ID)item.id) + "] Count [" + s.Count + "] Mean [" + s.Mean + "] STDEV [" + s.StandardDeviation + "] max ["+s.Maximum+"] min [" + s.Minimum + "] ");
            }
        }
    }
}
