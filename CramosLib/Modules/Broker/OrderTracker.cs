using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Framework.Modules.Broker
{
    public class OrderTracker
    {

        public Dictionary<long, List<string>> orders;

        public OrderTracker()
        {
            this.orders = new Dictionary<long, List<string>>();
        }

        public bool hasOpenOrders(Asset pAsset) => this.orders.ContainsKey(pAsset.id) && this.orders[pAsset.id].Count() > 0;


        public void expect(long pAssetID, string pLocalID)
        {
            if (this.orders.ContainsKey(pAssetID) == false)
                this.orders.Add(pAssetID, new List<string>() { pLocalID });
            else
                this.orders[pAssetID].Add(pLocalID);
        }

        public void unexpect(long pAssetID, string pLocalID)
        {
            if (this.orders.ContainsKey(pAssetID) && this.orders[pAssetID].Contains(pLocalID))
                this.orders[pAssetID].Remove(pLocalID);
        }

        public void resetFor(Asset pAsset)
        {
            if (this.orders.ContainsKey(pAsset.id))
                this.orders[pAsset.id].Clear();
        }

        public List<string> getOrders(long pAssetID)
        {
            if (this.orders.ContainsKey(pAssetID)==false)
                this.orders.Add(pAssetID, new List<string>());

            return this.orders[pAssetID];
        }

        public void synchOrdersWith(OrderUpdate pUpdate)
        {
            if (pUpdate.order.cid != null)
                this.unexpect(pUpdate.asset.Value, pUpdate.order.cid);

            var orders = this.getOrders(pUpdate.asset.Value);

            if (orders.Contains(pUpdate.rid))
            {
                if (pUpdate.isClosed)
                {
                    orders.Remove(pUpdate.rid);
#if !RELEASE
                    if (Timeline.DEBUG)
                        Log.debug("ORDERS", "Removed ("+pUpdate.rid+"), now have ("+orders.Count()+") remaining orders");
#endif
                }
            } else
            {
                if (pUpdate.isClosed == false)
                {
                    orders.Add(pUpdate.rid);
#if !RELEASE
                    if (Timeline.DEBUG)
                        Log.debug("ORDERS", "Tracking (" + pUpdate.rid + "), now have (" + orders.Count() + ")  orders");
#endif
                }
            }

            //Log.console("OrderTracker now has ("+orders.Count()+") for ("+Cramos.get().getAsset(pUpdate.asset.Value).fqsymbol+")");
        }
    }
}
