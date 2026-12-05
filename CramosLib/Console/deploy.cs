using Dapper;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Contrib.Train;

namespace Cramos.Commands
{
    public class deploy : Command
    {

        public override void help()
        {
            Log.console("deploy assets <PROD|LAB>");
            Log.console("deploy asis <PROD|LAB>");
            Log.console("deploy withimport <PROD|LAB>");
            Log.console("deploy prepare //prepares datasets by download tardis repo & launching compile commands");
        }


        public void main(string pEnabled)
        {
            this.cramos.setMute(pEnabled.matchYes());
        }


        async public Task<bool> testsync(string pAsset = "")
        {
            var asset = this.cramos.getAsset(pAsset);
            if (asset == null)
                throw new Fail("Asset not found");

            await this.mod<Sources>().syncAsset(asset, false);

            return true;

        }

        async public Task<bool> prepare()
        {

            var parms = new Params()
            {
                env =  Cramos.ENV.TEST.ToString(),
                report = "mail",
                logfile = "dailyRepoPrepare",
                logging = true
            };

            parms.workitems = this.cramos.getAssets().getAll(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED).ToSymbols();

            Log.info("TOOLS", "Prepare of datasets on following assets (" + parms.workitems.limit(99) + ")");

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");

            //parms.server = "dataserver";
            parms.label = "builddeploy";

            var result = GenericPlan.spawn(parms, GenericPlan.SERVICES.SYNC_REPO).start(Import.spawn(parms));

            if (result)
                Log.console("Launched repo sync & compile");
            else
                Log.console("Failed launch");


            return true;
        }

        async public Task<bool> withimport(string pEnv = null)
        {
         
            var parms = new Params()
            {
                env = this.evalEnv(pEnv).ToString(),
                report = "mail",
                logfile = "dailydeploy",
                logging = true
            };

            parms.workitems = this.cramos.getAssets().getAll(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED).ToSymbols();

            Log.info("TOOLS", "AutoCompile started on following assets ("+parms.workitems.limit(99)+") with delivery to ("+parms.env+")");

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets defined");

            parms.server = "dataserver";
            parms.label = "builddeploy";

            var result = Import.spawn(parms).start(GenericPlan.spawn(parms, GenericPlan.SERVICES.DEPLOY));

            if (result)
                Log.console("Launched compile & deploy");
            else
                Log.console("Failed launch");


            return true;
        }
        async public Task<bool> asis(string pEnv = null)
        {

            var parms = new Params()
            {
                env = this.evalEnv(pEnv).ToString(),
                report = "mail",
                logfile = "deployasis",
                logging = true
            };

            parms.workitems = this.cramos.getAssets().getAll(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED).ToSymbols();

            Log.console("Spawning deployment runner");

            var plan = GenericPlan.spawn(parms, GenericPlan.SERVICES.DEPLOY);

            if (plan == null)
                throw new Fail("Couldn't spawn plan, empty workitems?");

            return plan.start();
        }


        async public Task<bool> assets(string pEnv = null)
        {

            if (pEnv == null)
                throw new Fail("Please specify environment (" + Cramos.ENV.LAB.ToString() + ", " + Cramos.ENV.PROD.ToString() + ")");

            if ((pEnv.match(Cramos.ENV.LAB.ToString()) || pEnv.match(Cramos.ENV.PROD.ToString())) == false)
                throw new Fail("Env (" + pEnv + ") not supported");

            if (this.requestConfirm("Are you sure to deploy to (" + pEnv.ToString() + ")") == false)
                return true;

            Log.info("ASSETS", "Starting to deploy asset configurations & snapshots");

            await Utils.run(() =>
            {
                if (new Syncher(this.cramos, this.evalEnv(pEnv)).synch(true, false, true) == false)
                    Log.console("Synch failed...");
            });

            return true;
        }

        /*

        async public Task<bool> asis(string pEnv = null)
        {
            var env = this.evalEnv(pEnv);
   
            if (this.requestConfirm("Are you sure to deploy to (" + pEnv.ToString() + ")") == false)
                return true;

            Log.info("TOOLS", "Starting deploy...");

            new Thread(() =>
            {

                if (new Syncher(this.cramos, env).synch(true, true, true) == false)
                    Log.console("Synch failed...");


                Log.console("Deploy done");

            }).Start();

            Log.console("Launched in background");


            return true;
        }  */
    }
}
