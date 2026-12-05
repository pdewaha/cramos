using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class HeartbeatClient
    {
        private Cramos cramos;
        private Assets assets;

        public HeartbeatClient(Cramos pCramos, Assets pAssets)
        {
            this.cramos = pCramos;
            this.assets = pAssets;    
            this.execute();
            this.cramos.mod<Cron>().add(Cron.INTERVAL.FifteenSeconds, execute, "HeartbeatClient");
        }

        public void execute()
        {/*
            var workitems = this.assets.getEnabled().ToIDs();

            Log.debug("WRITER", "Heartbeat invocation with (" + workitems.Count() + ") work items");

            if (workitems.Count() > 0)
            {
                Counters.get().Heartbeats++;
                var account = this.cramos.mod<Exchanges>().getExchanges().First().Value.getSubAccount();
                Bus.notify(new HeartbeatUpdate(this.cramos.getRunID(), workitems, account));
            }             */
        }
    }
}
