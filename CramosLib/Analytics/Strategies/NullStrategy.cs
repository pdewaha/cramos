using System;
using System.Collections.Generic;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using Cramos;

namespace Cramos 
{
    public class NullStrategy : RemotableStrategyLogic
    {
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS;
        public override EXU.TYPE feeds => Feed.ALL_BUT_NOOB;

        public NullStrategy() : base()
        {
        }

        public NullStrategy(Params pParameters) : base(pParameters, new AtomicTradingAgent())
        {

        }

        public override void init()
        {
            base.init();
        }


        public override void callback(Asset pAsset, Instrument i, EXU pUpdate)
        {            
           
        }
              
    }
}
