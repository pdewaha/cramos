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
    public class Console : Cramos
    {


        public Console(Options pOptions) : base(MODE.CONSOLE, pOptions)
        {
        }


      

        async public override Task<bool> init()
        {
            //this.mod<Konsole>().setIndicatorsVisible(false);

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

                if (await this.assets.preloadAssets(false, false) == false)
                    Log.warning("ASSETS", "Couldn't load assets, ignoring");

                //    this.exit(Exit.CODES.START_ERROR, "Couldn't load assets");

                //await this.mod<Spooler>().start(this.assets.getSynchronicity(), Spooler.MODE.LIVE, null, this.assets);   

             
                if (await this.mod<Exchanges>().start() == false)
                    return false;

                await this.mod<Broker>().start();
                await this.mod<Cluster>().start();
                await this.mod<Processes>().start();

           //     this.mod<Cluster>().setInquiryAllowed(true);

                if (await this.mod<Accounting>().start() == false)
                    return false;

                this.setMute(false);

                this.mod<Network>().enableAssetTypes(this.getAssets().getSelected());


                this.mod<Konsole>().startInput();

/*                if (this.getOptions().command != null)
                    this.executeCommandLine(this.getOptions().command);*/
                
            }
            catch (Exception e)
            {
                Log.error("CONSOLE", "Exception during start on CONSOLE (" + e.Message+")", e);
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
            return "Interactive console";
        }

    
        public override bool receiveUpdate(iUpdate pUpdate)
        {

            if (base.receiveUpdate(pUpdate) == false)
                return false;
 
            //Log.info("UPDATES", "Received update ("+pUpdate.GetType().Name+")");
            
            

            if (pUpdate is PlanUpdate)
            {
                var update = pUpdate as PlanUpdate;

                Konsole.info(pUpdate.ToString(), Konsole.TYPE.CLUSTER, ConsoleColor.Magenta);
            }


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

        internal static void WriteLine(string heatmapStr)
        {
            throw new NotImplementedException();
        }
    }
}
