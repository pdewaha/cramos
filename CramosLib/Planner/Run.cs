using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics;
using System.Text;

namespace Cramos
{
    [Dapper.Contrib.Extensions.Table("Run")]

    public class Run
    {

        [ExplicitKey]
        public long id { get; set; }

        public long planid { get; set; }

        public long processid { get; set; }
        public String[] workitems { get; set; }
        
        public DateTimeOffset created { get; set; }
        public DateTimeOffset? updated { get; set; }
        public DateTimeOffset? started { get; set; }
        public DateTimeOffset? finished { get; set; }
        

        public Params context { get; set; }
        public Conclusion result { get; set; }

        public double progress { get; set; }        
        public long datapoints { get; set; }

        
        public int? exitcode { get; set; }

        public string output { get; set; }

        public Counters counters { get; set; }

        public string runtype { get; set; }

        public Run()
        {
            this.context = new Params();
            this.result = new Conclusion();
        }



        /*
            public List<string> toArguments()
            {
                var args = new List<string>();

    //            args.Add("--mode=boiler");

                if (this.context.verbose)
                    args.Add("--verbose=true");
                else
                    args.Add("--verbose=false");

    //            args.Add("--synchronize=false");
                //args.Add("--speed=precise");
                //args.Add("--runid=" + this.id);

                //foreach (var asset in this.workitems)
                 //   args.Add("--assets=" + asset);

                return args;
            }*/


        public double getDPS()
        {
            return this.getElapsed().TotalSeconds ==0  ? 0 : this.datapoints/this.getElapsed().TotalSeconds; 
        }

        public TimeSpan getElapsed()
        {
            if (this.started.HasValue == false)
                return TimeSpan.Zero;

            return (this.finished ?? Cramos.RealNow()) - this.started.Value;
        }
        public static Run spawn(Plan pPlan, Assets pAssets, Params pContext = null)
        {
            return spawn(pPlan, pAssets.getSelected().ToSymbols(), pContext);
        }

        public static Run spawn(Plan pPlan, string[] pWorkItems, Params pContext =null)
        {

            var run = new Run()
            {
                id = Cramos.getID(),
                created = Cramos.RealNow(),
                datapoints = 0,
                exitcode = null,
                finished = null,
                planid = pPlan.getID(),
                updated = Cramos.RealNow(),
                workitems = pWorkItems,
                runtype = pPlan.GetType().Name,
                context = pPlan.data.context.cloneAndMerge(pContext  ?? new Params() {  })
            };

            run.context.workitems = pWorkItems;

            Log.debug("PLAN", "Spawned run (" + run.id + ") for assets (" + String.Join(',', run.workitems) + ") of plan ("+pPlan.ToString()+")");

            Cramos.get().db.upsert<Run>(run);

            return run;
        }
        

        
    }
}
