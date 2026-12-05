using Dapper;
using Dapper.Contrib.Extensions;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class Cluster : Module
    {
        public const int HEARBEAT_INTERVAL = 1000;

        private Dictionary<long, NodeUpdate> nodes;
        private SemaphoreSlim mutex;
        private Speed dps;
        private Speed msgsps;
        private ClusterState state;
        private Dictionary<long, NodeUpdate> activeNodes => this.nodes.Values.Where(x => (Cramos.RealNow() - x.datetime).TotalMilliseconds < 2 * HEARBEAT_INTERVAL).ToDictionary(x=>x.runid.Value, x=>x);


        public Cluster(Cramos pCramos) : base(pCramos)
        {
            this.nodes = new Dictionary<long, NodeUpdate>();
            this.mutex = new SemaphoreSlim(1);
            this.dps = new Speed(4);
            this.msgsps = new Speed(2);

        }

        async public override Task<bool> init()
        {
            this.setInquiryAllowed(true);


            return true;
        }

        public void setInquiryAllowed(bool pEnabled)
        {
            if (pEnabled)
                this.cramos.addTimer("ClusterHearBeat", HEARBEAT_INTERVAL, async () => { await tick(); }, true);
            else
                this.cramos.removeTimer("ClusterHearBeat");
        }

        async public Task<List<NodeUpdate>> getNodeDetails()
        {
            List<NodeUpdate> result = null;

            try
            {
                await this.mutex.WaitAsync();

                result = activeNodes.Values.ToList();
            }
            catch (Exception e)
            {
                Log.error("CLUSTER", "Error fetching nodes", e);
            }
            finally
            {
                this.mutex.Release();
            }

            return result;
        }

        async public Task<ClusterState> getClusterState()
        {
            return this.state;
        }

        public void requestTradingSuspension(long? pAsset, string pReason, int pDurationInSeconds = Settings.TRADING_SUSPENSION_DURATION)
        {
            if (pDurationInSeconds > 0)
            {
                //Konsole.info("Sending trading suspension request to cluster for (" + pDurationInSeconds + "s)");
                Bus.notify(new SuspendTradingUpdate(pAsset, pReason, pDurationInSeconds));
            }
        }

        async public Task tick()
        {

            if (this.mutex.CurrentCount==0)
                return;

            if (this.mod<Network>().isEnabled == false)
            {
                Log.debug("CLUSTER", "Network disabled, not updated node data");
                return;
            }

            try
            {      
                this.mutex.Wait();

                this.sendNodeUpdate();

                this.nodes = this.activeNodes;
           
                var packetCount = this.mod<Network>().getPacketCount();
                var messages = this.msgsps.getSpeed(packetCount);
                var datapoints = this.nodes.Values.Sum(x => x.datapoints);
                var speed = this.dps.getSpeed(datapoints);

                this.state = new ClusterState()
                {
                    timestamp = Cramos.RealNow(),
                    env = this.cramos.environment.Value,
                    nodes = nodes.Count(),
                    memused = nodes.Sum(x => x.Value.memusage),
                    messagesdps = messages.HasValue == false ? 0 : messages.Value.throughput,
                    datapointsdps = Math.Max(0, speed.HasValue ? speed.Value.throughput : 0),
                };

                this.mod<Konsole>().drawState(this.state);             
            }
            catch (Exception e)
            {
                Log.error("CLUSTER", "Couldn't update heartbeat", e);
            }
            finally
            {
                this.mutex.Release();
            }
        }

       
        async public virtual Task<bool> start()
        {
            if (await base.start() == false)
                return false;

            // not cron by design
            await tick();

            return true;
        }

        private void sendNodeUpdate()
        {

            var payload = this.cramos.getActivityDescription();
            payload.runid = this.cramos.getRunID();
            payload.pid= this.cramos.getProcessID();
            payload.runner = this.cramos is Runner ? (this.cramos as Runner).getPlan().GetType().Name : this.cramos.GetType().Name;
            payload.start = this.cramos.getStarttime();
            payload.description = this.cramos.getDescription();
            payload.label = this.cramos.getLabel();
            payload.machine = this.cramos.getMachine();
            payload.memusage = (long)Utils.getMemoryUsedRaw();
            payload.datetime = Cramos.RealNow();
            payload.version = Cramos.get().getVersion();
            payload.container = Cramos.get().getOptions().container;
            this.nodes[payload.runid.Value] = payload;

            Bus.notifyNetwork(payload);
        }

        private bool amIConcerned(NodeUpdate pUpdate)
        {
            if (pUpdate.runid.HasValue && this.cramos.getRunID() == pUpdate.runid.Value)
                return true;

            if (pUpdate.label != null && this.cramos.getLabel()!=null && this.cramos.getLabel().onlyAlphaNumeric() == pUpdate.label.onlyAlphaNumeric())
                return true;

            return pUpdate.runid.HasValue==false && pUpdate.label==null;
        }
        public bool request(NodeUpdate.TYPE pType, long pID)
        {
            return request(pType, pID.ToString());
        }
        public bool request(NodeUpdate.TYPE pType, string pID)
        {

            Konsole.info("Cluster request (" + pType + ") to (" + (pID ?? "ALL") + ")", Konsole.TYPE.CLUSTER);

            Bus.notify(new NodeUpdate(pType) { runid = pID!=null && pID.isNumeric() ? long.Parse(pID) : null, label = pID!=null && pID.isNumeric() == false ? pID : null });

            return true;
        }

        public override bool receiveUpdate(iUpdate pUpdate)
        {
            if (base.receiveUpdate(pUpdate) == false)
                return false;

            if (pUpdate is NodeUpdate)
            {
                var update = pUpdate as NodeUpdate;

                if (update.getType() == NodeUpdate.TYPE.RESTART && this.amIConcerned(update))
                    this.cramos.exit(Exit.CODES.RESTART, "Restarting on user request");

                if (update.getType() == NodeUpdate.TYPE.KILL && this.amIConcerned(update))
                {
                    if (this.cramos is Planner)
                    {
                        this.mod<Processes>().killAll();
                        Task.Delay(1000).Wait();
                    }

                    Log.file("kills", "Process of type ("+this.cramos.GetType()+") and run id ("+this.cramos.getRunID()+") got killed");

                    this.cramos.exit(Exit.CODES.USER_REQUEST, "Killed by user request");
                }

                if (update.getType() == NodeUpdate.TYPE.KILLKILL)
                {
                    Log.file("kills", "Process of type (" + this.cramos.GetType() + ") and run id (" + this.cramos.getRunID() + ") got killkilled");
                    this.mod<Processes>().kill(update.runid.HasValue ? update.runid.Value.ToString() : update.label);
                }

                if (update.getType() == NodeUpdate.TYPE.UPDATE)
                {
                    try
                    {
                        this.mutex.Wait();
                        this.nodes[update.runid.Value] = update;
                    }
                    finally
                    {
                        this.mutex.Release();
                    }                    
                }
            }

            return true;
        }
    }
}
