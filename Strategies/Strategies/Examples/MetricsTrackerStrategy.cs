using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Strategies.Strategies.Repo
{

    public class MetricsTrackerStrategy : RemotableStrategyLogic
    {
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS;
        public override EXU.TYPE feeds => Feed.ALL;

        MetricsTracker satellite = null;
  
        public MetricsTrackerStrategy(Params pParameters) : base(pParameters)
        {

        }

        public override void init()
        {
         
        }

        public override void callback(Asset a, Instrument i, EXU x)
        {
            //Environment.Exit(0);
        }

    }
}
