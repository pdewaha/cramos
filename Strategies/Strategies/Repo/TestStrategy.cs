using System;
using System.Collections.Generic;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;

namespace Cramos.Strategies.Strategies.Repo
{
    public class TestStrategy : RemotableStrategyLogic
    {
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS;
        public override EXU.TYPE feeds => Feed.ALL;

        public TestStrategy(Params pParameters) : base(pParameters, new AtomicTradingAgent())
        {

        }

        public override void init()
        {

        }


        public override void callback(Asset pAsset, Instrument i, EXU pUpdate)
        {

        }


        public bool extrade(EXU.TYPE pType)
        {
            /*
            if (pType == EXU.TYPE.FUNDINGFEE)
            {
                var halt = true;
            }

            if (isBusy)
                return true;

            if (haveOpenOrders)
                return true;

            if (havePosition == false && goesUp())
            {
                agent.openNow((decimal)this.parms.tradesize.Value, "BUYNOW");
                return true;
            }

            if (havePosition && goesDown())
            {
                agent.sellNow(position.size);
                return true;
            }
            */

            return true;
        }

       
    }
}
