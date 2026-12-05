using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Benchmark : Plan
    {

        public override bool created()
        {
            if (base.created() == false)
                return false;

            return true;
        }

        public override Run spawnRun()
        {
            var run = base.spawnRun();
            if (run == null)
                throw new Fail("Base Spawn fail");

            var workitem = this.popWorkItem();
            if (workitem==null)
                throw new Fail("No work items");

            //this.assets.getUsingPolicy(remaining[0])
            return Run.spawn(this,new string[] { workitem }, new Params() { 
                count = Math.Max(this.data.context.count ?? 0, 1), 
                livelog = true,
            });
        }

        async public override Task<bool> executeRun(Run pRun)
        {
            if (await base.executeRun(pRun) == false)
                return false;

            var count = pRun.context.count;

            int i = 0;
            int setSize = 1000000;

            for (i = 0; i < count; i++)
            {
                
                for (int j = 0; j < setSize; j++)
                {
                    
                    if (j % 100 == 0)
                        this.setRunProgress((i*j) / ((double)count*setSize), 100);

                    MD5.Hash("Let's test the speed of this cluster");
                    
                }

                Log.info("BENCHMARK", "Finished work set ("+(i+1)+"/" + count + ") on run ("+pRun.id+")");
            }

            Log.debug("RUNNER", "Calculated ("+count+"*"+setSize+") md5 hashes");

            Bus.notify(new MaterializedHistoryEnded(Cramos.RealNow())/*, true*/);

            return true;
        }

        public override bool runDatasetFinished(Run pRun)
        {
            if (base.runDatasetFinished(pRun) == false)
                return false;

            this.cramos.exit(Exit.CODES.OK, "Reached test limit");

            return true;
        }

        public override bool runProcessEnding(Run pRun)
        {
            if (base.runProcessEnding(pRun) == false)
                return false;

            Log.info("TEST", "Test process ending");

            // write last time trackingprogress?

            return true;
        }

        public override bool runFinished(Run pRun)
        {
            if (base.runFinished(pRun) == false)
                return false;

            Log.info("TEST", "Test run finished");

            return true;
        }

        public override bool planFinished(STATE pState, string pError=null)
        {
            // when count full
            if (base.planFinished(pState, pError) == false)
                return false;

            // Dump tracking progress

            return true;
        }

        async public override Task<string> getDescription()
        {
            return "MD5 benchmark with ("+this.getWorkItemCount()+") items";
        }

        public override bool receiveUpdate(iUpdate pUpdate)
        {
            if (base.receiveUpdate(pUpdate) == false)
                return false;
    

            if (pUpdate is MaterializedHistoryEnded && this.run != null)
            {
                this.runDatasetFinished(this.run);
            }


            return true;
        }


        public static Plan spawn(Params pParams = null)
        {
            return Plan.spawn<Benchmark>(pParams ?? new Params()
            {
            });
        }
    }
}
