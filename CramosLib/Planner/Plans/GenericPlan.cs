using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Terminal.Gui;

namespace Cramos
{
    public class GenericPlan: Plan
    {
        public static string TAG = typeof(GenericPlan).Name;

        public enum SERVICES
        {
            DEPLOY, SYNC_REPO
        };

        public GenericPlan() : base()
        {
        }
         

        public override Run spawnRun()
        {
            this.cramos.setMute(false);
            var run = base.spawnRun();
             if (run == null)
                throw new Fail("Base Spawn fail");
          
            var assets = this.popAssets();
            if (assets==null)
                throw new Fail("No assets found");

            return Run.spawn(this, assets.ToSymbols(), new Params() 
            {         
                service  = this.data.context.service,
                env = this.data.context.env ?? Cramos.ENV.LAB.ToString()
            });
        }

        async public override Task<bool> executeRun(Run pRun)
        {
            this.cramos.setMute(false);
            if (await base.executeRun(pRun) == false)
               new Fail("Base run failed");

            this.assets = await getAssetsFrom(pRun);

            var assets = this.assets.getSelected(Asset.FLAGS.WHITELISTED| Asset.FLAGS.SANE);
            if (assets == null || assets.Count()==0)
                new Fail("Couldn't find asset");

            switch (pRun.context.service)
            {
                case (int)SERVICES.DEPLOY:
                    await this.deploy(pRun);
                    break;

                case (int)SERVICES.SYNC_REPO:
                    await this.syncRepo(pRun);
                    break;


                default:
                    Log.error("GENERICPLAN", "Unknown service on generic plan (" + pRun.context.service + ")");
                    break;
            }

            this.cramos.exit(Exit.CODES.OK, "Reached test limit");

            return true;
        }

        async public Task<bool> syncRepo(Run pRun)
        {
            var leecher = new Repo(false);

            await leecher.start(5);

            return true;
        }

        async public Task<bool> deploy(Run pRun)
        {
            /*await Utils.run(() =>
            {*/
                if (new Syncher(this.cramos, Enum.Parse<Cramos.ENV>(pRun.context.env, true)).synch(false, false, true) == false)
                    Log.error("GenericPlan", "Synch failed...");
            //});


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
        public override bool receiveUpdate(iUpdate pUpdate)
        {
           

            return true;
        }

        public override bool created()
        {
            if (base.created() == false)
                return false;

            return true;
        }

        public static Plan spawn(Params pParams, GenericPlan.SERVICES pService, string pLabel=null)
        {
            pParams.service = (long)pService;

            return Plan.spawn<GenericPlan>(pParams, pLabel ?? pService.ToString());
        }

    }

}
