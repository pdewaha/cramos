using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Template : Plan
    {

        public override bool created()
        {
            if (base.created() == false)
                return false;

            return true;
        }

        /*
        async public override Task<bool> startPlan()
        {
            // save workitem in table
            if (await base.startPlan() == false)
                return false;


            return true;
        }
        */

        public override bool planFinished(STATE pState, string pError = null)
        {
            // when count full
            if (base.planFinished(pState, pError) == false)
                return false;

            return true;
        }


        public override Run spawnRun()
        {
            var run = base.spawnRun();
            if (run == null)
                throw new Fail("Base Spawn fail");



            return run;
        }


        async public override Task<bool> executeRun(Run pRun)
        {
            if (await base.executeRun(pRun) == false)
                return false;

//            this.mod<Decider>().setTradingEnabled(true);


            //            var plan = await this.getData();

            return true; // or spooler start
        }

        public override bool runProcessActivated(Run pRun)
        {

            if (base.runProcessActivated(pRun) == false)
                return false;

            return true;
        }

        public override bool runDatasetFinished(Run pRun)
        {
            if (base.runDatasetFinished(pRun) == false)
                return false;

//            this.cramos.exit(Exit.CODES.OK, "Simulation run finished");

            return true;
        }

        public override bool runProcessEnding(Run pRun)
        {
            if (base.runProcessEnding(pRun) == false)
                return false;

            //await this.analyzeRun();

            return true;
        }

        public override bool runFinished(Run pRun)
        {
            if (base.runFinished(pRun) == false)
                return false;

            return true;
        }

        async public override Task<string> getDescription()
        {
            return await base.getDescription();
        }

        public override bool receiveUpdate(iUpdate pUpdate)
        {

            if (base.receiveUpdate(pUpdate) == false)
                return false;

          
            return true;
        }
        public static Plan spawn(Assets pAssets, Params pParams = null)
        {
            return Plan.spawn<Template>(pAssets, pParams ?? new Params()
            {
            });
        }

    }
}
