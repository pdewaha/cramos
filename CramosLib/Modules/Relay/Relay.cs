using Cramos;
using Cramos.Commands;
using Google.Protobuf.WellKnownTypes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Relay : Module
    {
        private ExchangeQueue eq;
        private Tardis tardis;        
        long? earliest;
        private Action<EXU> callback;
        private Assets assets;
        private bool streamActive;
        private bool pivoted;
  
        public Relay(Cramos pCramos) : base(pCramos)
        { 
        }

        async public override Task<bool> init()
        {
            this.tardis = new Tardis(this.cramos);            
            this.eq = new ExchangeQueue(this.cramos, this.exchangeQueueReceiver);
            //this.eq.setBuffering(true)
       
            await this.eq.start();

            return true;
        }

        public void enqueue(EXU pItem)
        {
        //    Log.debug("RELAY", "Enqueing "+pItem.getType()+" Q size now ("+this.eq.getQueueSize()+") with delay ("+((pItem.delay/10d))+")");

            if (this.earliest.HasValue == false)
                this.earliest = pItem.serverTS;

            this.eq.ingest(pItem);
        }

        public long? getEarliest()
        {
            return this.earliest;
        }

        public void openPipe()
        {
            this.eq.setBuffering(false);
        }

        public void dispatchOrderUpdate(OrderUpdate pUpdate)
        {
            Bus.notifyLocal(pUpdate);
        }

        public bool isStreamActive()
        {
            return this.streamActive;
        }

        public TardisAPI getAPI()
        {
            if (this.tardis.getAPI()==null)
                this.tardis.init(Cramos.get().getAssets());

            return tardis.getAPI();
        }

        public void stopStream()
        {
            this.tardis.stopStream();
            this.streamActive = false;
        }
         
        public void exchangeQueueReceiver(EXU pX)
        {
            if (this.callback != null)
            {
                this.callback(pX);
                return;
            }

            var asset = Cramos.get().getAsset(pX.asset);

            if (pivoted == false && asset.hasFlags(Asset.FLAGS.ENABLED)) {

                if (asset.instrumentMng.last.serverTS > pX.serverTS)
                {
                    Log.debug("RELAY", "Received streamed (" + pX.GetType().Name + ") from EQ for (" + asset.fqsymbol + ") but throttled");
                }
                else
                {
                    pivoted = true;
                    Log.debug("RELAY", "Relay pivoted on (" + asset.getFQSymbol() + ")");
                }
            }
            
            if (asset != null && asset.isEnabled && pivoted)
            {
              //  Log.debug("RELAY", "Received streamed ("+pX.GetType().Name+") from EQ for (" + asset.fqsymbol + ") at ts (" + pX.datetime.ms() + ")");

                pX.id = asset.instrumentMng.last.id+1;

                Bus.publishData(asset, pX);
            }
               
        }


        public void startStream(Assets pAssets, Action<EXU> pCallback=null, TaskCompletionSource<bool> pStreamStarted=null)
        {
            var streamStarted = pStreamStarted;
            this.pivoted = false;
            this.callback = pCallback;
            this.assets = pAssets;
            this.tardis.init(pAssets);
            this.tardis.stream((x)=>
            {
                // Log.console("Enqueing");
                if (streamStarted != null) {
                    streamStarted.SetResult(true);
                    streamStarted = null;
                    Log.info("RELAY", "Received first exu at server time (" + x.serverTS.nanos()+")");                    
                }

                this.enqueue(x);     
            });

            this.streamActive = true;
        }

        async public override Task close()
        {
            if (this.eq!=null)
                this.eq.close();

            if (this.tardis!=null)
                this.tardis.close();
        }
    }
}
