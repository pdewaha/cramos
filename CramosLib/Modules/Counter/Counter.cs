using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.Collections.Concurrent;
using Newtonsoft.Json;

namespace Cramos
{
    public class Counter : Module
    {
        public const int INDICATOR_REFRESH_TIME = 2000;
        public class pad
        {
            public double value => history.Count()> 0 ? history[0] : Double.NaN;
            public RingBuffer<double> history;
            public double max;
            public Speed speed;
            public double throughput;
        }

        private List<string> properties;
        private Dictionary<string, pad> buffer;
        private bool running;

        public static int OrderBookCookingFails { get; internal set; }

        public Counter(Cramos pCramos) : base(pCramos)
        {
      
        }

        async public override Task<bool> init()
        {
            this.properties = Counters.get().getProperties();
            this.buffer = new Dictionary<string, pad>();

            foreach (var item in this.properties)
                this.buffer.Add(item, new pad() {
                    history = new RingBuffer<double>(180), 
                    max = 0,
                    speed = new Speed(),
                    throughput = 0
                });

            this.cramos.addTimer("NoteValues", INDICATOR_REFRESH_TIME, historize);

            return true;
        }

        async public Task historize()
        {

            string last = null;

            try
            {
                if (running)
                    return;

                running = true;

                Counters.get().Uptime = Math.Round(this.cramos.getUptime().TotalMinutes);

                if (this.properties != null)
                {
                    foreach (var item in this.properties)
                    {
                        last = item;
                        var val = Counters.get().getByName(item);
                        this.buffer[item].history.Add(val);
                        this.buffer[item].max = (double)Math.Max(val, this.buffer[item].max);

                        var snapshot = this.buffer[item].speed.getSpeed((long)val);
                        if (snapshot.HasValue)
                            this.buffer[item].throughput = snapshot.Value.throughput;


                    }
                    this.mod<Konsole>().setIndicators(getIndicators().ToDictionary(x => x.Key, x => ((double)x.Value.value, x.Value.throughput)));
                }
                

            } catch (Exception e)
            {
                Log.error("HISTORIZER", "Historization error ("+e.Message+") on counter ("+last+")", e);
            }
            finally
            {
                running = false;
            }
        }

        public void dumpCounters(bool pFilterZeros)
        {

            var m = new Matrix(30);

            if (this.buffer == null)
            {
                Log.console("[Empty Counters]");
                return;
            }

            foreach (var item in this.buffer)
            {
                if (item.Value.history.Count()==0)
                    continue;

                if (pFilterZeros && item.Value.value == 0)
                    continue;

                m.add("Counter", item.Key);
                m.add("Value", item.Value.value.R(2));
                m.add("Max", item.Value.max.R(2));
                m.add("#/s", item.Value.throughput.R(2));

            }

            m.printVertical(x => Log.console(x, true));
        }

        public Dictionary<string, pad> getIndicators()
        {
            return this.buffer; //.ToDictionary(x => x.Key, x => ((double)x.Value.history[0], x.Value.throughput));
        }

        async public override Task close()
        {
            await this.historize();


            await base.close();
        }
         
        async public Task log()
        {
            /*if (this.cramos.isMute())
                return;                

            var counters = this.buffer.Select(x => x.Key + "=" + x.Value.history[0]);

            Log.info("COUNTER", String.Join(", ", counters));
 */
        }

        
    }
}
