using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos.Strategies.Strategies.Repo
{
    public class NullStrategy : RemotableStrategyLogic
    {
        public override EXU.TYPE feeds => EXU.TYPE.TRADE;
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS | IStrategy.FLAGS.VERBOSE;

        public NullStrategy(Params pParameters) : base(pParameters, new AtomicTradingAgent())
        {

        }

        public override void init()
        {
        }

        public override void callback(Asset pAsset, Instrument i, EXU pUpdate)
        {
            
        }
    }
}
