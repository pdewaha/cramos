using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CryptoExchange.Net.Authentication;

using Newtonsoft.Json;


// https://github.com/JKorf/FTX.Net

namespace Cramos
{
    public class Notebooks : Cramos
    {

        public Notebooks(Options pOptions) : base(MODE.CONSOLE, pOptions)
        {
        }


        async public Task<bool> executeCommandLine()
        {

            Log.debug("CONSOLE", "Finished");

            return true;
        }

        async public override Task<bool> init()
        {
            if (await base.init() == false)
                return false;


            return true;
        }



        async override public Task<bool> start()
        {
            try
            {
                if (await base.start() == false)
                    return false;

                await this.executeCommandLine();

                if (await this.assets.preloadAssets(true, true) == false)
                    Log.warning("ASSETS", "Couldn't load assets, ignoring");

                //    this.exit(Exit.CODES.START_ERROR, "Couldn't load assets");

                //await this.mod<Spooler>().start(this.assets.getSynchronicity(), Spooler.MODE.LIVE, null, this.assets);   

                if (await this.mod<Exchanges>().start() == false)
                    return false;

                await this.mod<Broker>().start();
                await this.mod<Cluster>().start();
                await this.mod<Processes>().start();

                if (await this.mod<Accounting>().start() == false)
                    return false;

                this.setMute(true);

                this.mod<Network>().enableAssetTypes(this.getAssets().getSelected());

            }
            catch (Exception e)
            {
                Log.error("CONSOLE", "Exception during start on CONSOLE (" + e.Message + ")", e);
                //  this.exit(Exit.CODES.EXCEPTION);
            }
            finally
            {
                /*     if (this.options.daemon == false)
                         this.exit(Exit.CODES.OK);        */
            }

            return true;
        }

        public override string getDescription()
        {
            return "Interactive notebook";
        }

        public override bool receiveUpdate(iUpdate pUpdate)
        {

            if (base.receiveUpdate(pUpdate) == false)
                return false;

            //Log.info("UPDATES", "Received update ("+pUpdate.GetType().Name+")");
             
            return true;
        }

        public override NodeUpdate getActivityDescription()
        {
            return new NodeUpdate(NodeUpdate.TYPE.UPDATE)
            {
                progress = null,
                planid = null,                
            };
        }
    }
}
