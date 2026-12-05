using Cramos;
using Newtonsoft.Json;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Cramos 
{
    abstract public class UniqueAssetStrategy : Model, IStrategy, IReceivable
    {
        abstract public IStrategy.FLAGS flags { get; }
        
        public BrokerAgent agent;
        public Asset asset;
        public DecisionFilter filter;
        public Position position => asset.position;

         

        public UniqueAssetStrategy() : base() { }

        public UniqueAssetStrategy(Params pParams, BrokerAgent pAgent=null) : base(string.Join(',', pParams.workitems))
        {
            parms = pParams; //.cloneAndMerge(getDefaultParms());
            filter = new DecisionFilter(this, true);
            agent = pAgent ?? new NullAgent();
            agent.setStrategy(this);
        }

        public List<string> getDimensions()
        {
            return base.getVariables(false).Where(x => true).Select(x => x.name).ToList();        
        }


        public virtual bool receiveUpdate(iUpdate pUpdate)
        {

            filter.receiveUpdate(pUpdate);
            agent.receiveUpdate(pUpdate);

            return true;
        }

        abstract public void callback(Asset pAsset, Instrument i, EXU pEXU);

        public sealed override void receiveFeed(Asset pAsset, Instrument pI, EXU pEXU)
        {
            Counters.get().DecisionInquiries++;

            try
            { 
                //this.semaphore.Wait();
                if (filter.allowDecision(pAsset, pEXU, Cramos.get().isProd()) == false)
                {
                    Counters.get().DecisionFiltered++;
                    return;
                }

                agent.clean();
                callback(pAsset, pI, pEXU);
                agent.execute();
            }
            catch (DatapointBufferTooSmall e)
            {

                Log.debug("DECIDER", "DataPoints not ready for analysis on (" + pAsset.fqsymbol + ")");

                Counters.get().filterAssetIncomplete++;
            }
            catch (NonData e)
            {
                Counters.get().filterNonDataEx++;
                Log.warning("DECIDER", "Skipping decision, due to non data event");
            }
            catch (Exception e)
            {
                Log.error("EXCEPTION", "During evaluation of model (" + e.Message + ") on asset (" + pAsset.fqsymbol + ")", e);
            }
            finally
            {
                agent.clean();
                //this.semaphore.Release();
            }

        }

        public override int hash()
        {
            return (new { parms = JsonConvert.SerializeObject(parms), other = base.hash() }).GetHashCode();
        }
    }
}
