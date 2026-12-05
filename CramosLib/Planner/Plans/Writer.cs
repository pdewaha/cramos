using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Writer : Plan
    {

        public static string TAG = typeof(Writer).Name;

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

            var assets = this.popAssets(this.data.context.isolation ? 1 : null);
            if (assets == null || assets.Count() == 0)
                throw new Fail("No assets found");

            return Run.spawn(this, assets.Select(x => x.fqsymbol).ToArray(), new Params()
            {

                start = Utils.roundToDay(Cramos.RealNow()),
                social = Cramos.get().config.socialEnabled,
                //   stop = this.data.context.stop ?? Utils.roundToDay(Cramos.RealNow()),
            });

            return run;
        }


        async public override Task<bool> executeRun(Run pRun)
        {
            if (await base.executeRun(pRun) == false)
                throw new Fail("Base fail");

            this.mod<Network>().enableAssetTypes(this.cramos.getAssets().getSelected());

            //this.heartbeat = new HeartbeatClient(this.cramos, this.assets);                       

            Log.trace("WRITER", "Ready for ("+this.run.workitems.limit(999)+")");

            return true;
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

        public override bool planFinished(STATE pState, string pError = null)
        {
            // when count full
            if (base.planFinished(pState, pError) == false)
                return false;
            return true;
        }
         
        async public override Task<string> getDescription()
        {
            return "Writer ("+this.run.workitems.limit(25)+"), ("+this.run.workitems.Count()+"#) logged ("+this.run.datapoints+")";
        }

        public override void receiveData(Asset pAsset, EXU pUpdate)
        {

            Counters.get().Trades++;

            if (this.run.workitems.Contains(pAsset.fqsymbol))
            {
                this.run.datapoints++;

                var writer = this.mod<FileHistorizer>().addDatasets("fundamentals");

                writer.write(pUpdate);

            }
        }

       

        public override void reportProgress()
        {
            
            base.reportProgress();
/*
            var metadata = speedmeter.getSpeed(this.run.datapoints);
            if (metadata == null)
                return;

            Log.info("WRITER", "Writer ["+this.run.id+"] with (" + metadata.Value.throughput.R(2) + " dp/s) had until now ("+this.run.datapoints+") datapoints");*/
        }
         
        public static Plan spawn(Params pParams = null)
        {
            return Plan.spawn<Writer>(pParams);
        }
    }
}
