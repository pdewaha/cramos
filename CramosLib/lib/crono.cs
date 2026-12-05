using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace Cramos
{
    public class crono : IDisposable
    {        
        private static Dictionary<string, crono> cronoDirectory = new Dictionary<string, crono>();

        private Stopwatch watch;
        private DateTimeOffset creationTime;
        private string name;
        protected double totalAccumulated;

        private int samples;
        protected TimeSpan? runtime;

        public crono(string pName)
        {
            this.creationTime = DateTimeOffset.UtcNow;
            this.name = pName;
            this.watch = new Stopwatch();
            cronoDirectory[pName] = this;

        }

        public TimeSpan getRuntime()
        {
            if (this.runtime.HasValue == false)
            {                
                if (this.watch.IsRunning==false)
                    return TimeSpan.Zero;

                stopAndLog(false);
            }
                

            return this.runtime.Value;
        }

        public double getThroughputFor(double pAmount)
        {
            return this.getRuntime().TotalSeconds==0 ? Double.PositiveInfinity : pAmount / (double)this.getRuntime().TotalSeconds;
        }

        public string getPrettyRuntime()
        {
            return Utils.TimeToPretty(getRuntime());
        }

        public TimeSpan getTotalRuntime()
        {
            return new TimeSpan(0,0,(int)totalAccumulated);
        }

        public void start()
        {
        /*    if (DateTime.Now.Ticks % 10 != 0)
                return;*/

            if (this.watch.IsRunning == false)
            {
                samples++;
                this.watch.Start();
            }


        }

        public void stopAndLog(bool pLog=true)
        {

            if (this.watch.IsRunning == false)
            {
                //Log.warning("CRONO", "Crono (" + this.name + ") has never being started, can't report on timings");
                return;
            }

            this.runtime = this.watch.Elapsed; 

            this.watch.Stop();
            this.watch.Reset();
            
            this.totalAccumulated += this.runtime.Value.TotalSeconds;

            if (pLog)                
                Log.info("CRONO", this.ToString());
        }

        public override string ToString()
        {
            var runtime = this.getRuntime().TotalSeconds;
            var totalRuntime = (DateTimeOffset.UtcNow - this.creationTime).TotalSeconds;
            var relation = Math.Round(100 * totalAccumulated / totalRuntime);

            return "(" + this.name + ") with ("+this.samples+") samples, took (" + runtime + " s), totally accumulated (" + totalAccumulated.print() + "), vs total runtime (" + relation + "%)";
        }

        public static crono start(string pLabel)
        {

            var crono = spawn(pLabel);
    //        crono.start();

            return crono;
        }

        public static crono spawn(string pLabel)
        {

            if (cronoDirectory.ContainsKey(pLabel)==false)
                cronoDirectory.TryAdd(pLabel, new crono(pLabel));

            cronoDirectory[pLabel].start();

            return cronoDirectory[pLabel];
        }



        public static void reset()
        {
            cronoDirectory.Clear();
        }
        public static void dump()
        {

            var m = new Matrix(15);

            Log.info("REPORT", "Biggest consumers");

            foreach (var crono in cronoDirectory)
            {
                var runtime = crono.Value.getRuntime().TotalSeconds;
                var totalRuntime = (DateTimeOffset.UtcNow - crono.Value.creationTime).TotalSeconds;
                var relation = (crono.Value.totalAccumulated / totalRuntime);

/*                if (crono.Value.totalAccumulated < 0.05)
                    continue;*/

                m.add("Function".PadRight(30), crono.Key.PadRight(30));

                
                m.add("Last Run", runtime.R(4) + "s");
                m.add("Accumulated",  crono.Value.totalAccumulated.R() + "s");
                m.add("Samples", crono.Value.samples.ToString());
                m.add("Overall ratio",  relation.Percent());
            }

            m.printVertical(x => Log.info("CRONO", x));
         

        }

        public static void remove(string name)
        {
            if (cronoDirectory.ContainsKey(name))
                cronoDirectory.Remove(name);
        }


        public void Dispose()
        {
            this.stopAndLog(false);
        }
    }
}
