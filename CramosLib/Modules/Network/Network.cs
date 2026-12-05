using Dapper;
using Newtonsoft.Json;
using Npgsql;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    
    public class Network : ConcurrentWorker<iUpdate>
    {    
       
        protected double packetCount;
        protected bool wireshark;
        protected Dictionary<string, Type> channelLookup;
        protected bool subscribed;
        protected SemaphoreSlim semaphore;
        protected Thread waiter;
        protected long? maxID;
        protected List<Type> linkedTypes;
        protected List<Type> listenTypes;
        protected long idCounter;
        protected double last;
        protected bool verbose;
        protected List<Type> firewall;
        public bool isEnabled;
        public IO io;


        public Network(Cramos pCramos) : base(pCramos)
        {
            this.last = 0;
            this.subscribed = false;
            this.idCounter = 0;
            this.semaphore = new SemaphoreSlim(1);
            this.channelLookup = new Dictionary<string, Type>();
            this.firewall = new List<Type>() {  typeof(AssetTypeUpdate) };
            this.isEnabled = true;
            this.wireshark = false;            
        }


        public void setWireShark(bool pEnabled)
        {
            this.wireshark =    pEnabled;
        }

        async public override Task<bool> init()
        {

            this.io = this.cramos.mod<DBMS>().getIO();

            return true;
        }

      

        public void setEnabled(bool pEnabled)
        {
            Log.info("NETWORK", "Setting network to (" + pEnabled + ")");

            this.isEnabled = pEnabled;
        }

        public void toggleVerbose()
        {
            this.verbose = !this.verbose;

            Log.info("NETWORK", "Setting network verbosity to ("+this.verbose+")");
        }

        public bool isVerbose()
        {
            return verbose;
        }

        public void enableAssetTypes(List<Asset> pSubscribeForUpdatesToAsssets, bool pOrderBooksToo=false)
        {
            this.firewall = this.firewall.Where(x=>x!=typeof(AssetTypeUpdate)).ToList();
            
            // OLD SCHEMA ############################################################
            return;

            if (pSubscribeForUpdatesToAsssets != null)
            {
                foreach (var asset in pSubscribeForUpdatesToAsssets)
                {
                    if (pOrderBooksToo)
                        this.io.subscribe(asset.getExchange().ToString(), asset.symbol, "feeds", "*");
                    else
                        this.io.subscribe(asset.getExchange().ToString(), asset.symbol, "feeds", "trades");

                    this.io.subscribe(asset.getExchange().ToString(), asset.symbol, "orders", cramos.getAccount());
                }
            }
        }


        public void blockAssetTypes()
        {
            this.addFirewall(new List<Type>() { typeof(AssetTypeUpdate) }); 
        }

        public void addFirewall(List<Type> pBlockingList)
        {
            this.firewall.AddRange(pBlockingList);
        }
     
        private void receivePayload(iUpdate pUpdate)
        {
            if (pUpdate == null || this.isEnabled == false)
                return;

            var blocked = this.isFiltered(pUpdate);

            if (this.cramos.mod<Network>().isVerbose() /*&& (pUpdate is NodeUpdate)==false*/)
                Log.info("NETWORK", "<<< " + (blocked ? "[FILTERED] ": "") + pUpdate.GetType().Name + " @ " + /*pUpdate.channel + */": " + pUpdate.ToString());

       //     Log.console("RECEIVED " + pUpdate.GetType().Name);
            if (blocked==false)
            {
                if (pUpdate.source != this.cramos.getRunID())
                {
                    packetCount++;

                  //  pUpdate.reception = Cramos.Now();
                    this.enqueue(pUpdate, false, false);
                }
            }                           
        }


        async public override Task<bool> start()
        {

            if (subscribed)
                return false;

            if (await base.start() == false)
                return false;

            this.subscribed = true;


            this.io.setPayloadCallback(this.receivePayload);

            this.io.subscribe(IO.GLOBAL_CHANNEL);

            return true;
        }

        public long getPacketCount()
        {
            return (long) this.packetCount;
        }
        
        private bool isFiltered(iUpdate pUpdate)
        {

            if (pUpdate == null)
                return true;

            if (pUpdate.isLocal())
                return true;

            foreach (var rule in this.firewall)
                if (pUpdate.GetType().Equals(rule) || pUpdate.GetType().IsSubclassOf(rule))
                    return true;

            return false;
        }
     
        public void broadcast(iUpdate pUpdate)
        {        
            if (pUpdate != null && pUpdate is ifSpoolable)
            {
                this.sendNotification(pUpdate);                
                Counters.get().MessageOut++;                
            }
        }


        private bool sendNotification(iUpdate pUpdate)
        {    
            try
            {
    //            Konsole.info("Sending ("+pUpdate.GetType().Name+") to network");

                this.semaphore.Wait();               

                if (pUpdate == null || (pUpdate is ifSpoolable == false) || pUpdate.isFromNetwork)
                    return true;

                if (this.firewall.Where(x=> pUpdate.GetType().IsSubclassOf(x)).Count()>0)
                        return true;

                if (this.wireshark)                
                    Log.info("SHARK", "Sending (" + pUpdate.GetType().Name + ")\n" + JsonConvert.SerializeObject(pUpdate));

                this.io.publish(pUpdate);

                if (this.cramos.mod<Network>().isVerbose() /*&& (pUpdate is NodeUpdate)==false*/)
                    Log.info("NETWORK", ">>> " + pUpdate.GetType().Name + " @ " /*+ pUpdate.channel */+ ": " + pUpdate.ToString());

            }
            catch (Exception e)
            {
                Log.error("DB", "Exception during (" + pUpdate.GetType().Name + ") notification (" + e.Message + ")", e);
            }
            finally
            {
                semaphore.Release();
            }

            return true;
        }
        /*
     
        public static string getChannelNameFor(Type pType)
        {
            if (new List<Type>(pType.GetInterfaces()).Contains(typeof(ifSpoolable)))
                return Network.CHANNEL_NAME + "_" + pType.Name.ToLower();

            return null;
        }

        public static string getChannelNameFor(Update pUpdate)
        {
            return getChannelNameFor(pUpdate.GetType());
        }
        */

        public bool unsubscribe()
        {
            this.io.unsubscribe();
            subscribed = false;
            return true;
        }

        protected override bool callback(iUpdate pPayload)
        {
            
            if (pPayload.source == this.cramos.getRunID())
                return true;
            /*
            foreach (var sub in subscribers)
            {
                if (pPayload.GetType() == sub.type)
                {                    
                    sub.callback(pPayload);

                    if (sub.exclusive)
                    {
                        Log.debug("NETWORK", "Rerouting package (" + pPayload.GetType().Name + ")");
                        return true;
                    }
                }
            }*/

            Bus.notifyLocal(pPayload);

            return true;
        }
    }
}
