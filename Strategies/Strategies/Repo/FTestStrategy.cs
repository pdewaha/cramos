using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;

namespace Cramos.Strategies.Strategies.Repo
{

    public class FTestStrategy : RemotableStrategyLogic
    {
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS | IStrategy.FLAGS.VERBOSE;
        public override EXU.TYPE feeds => Feed.ALL;


        public FTestStrategy(Params pParameters) : base(pParameters)
        {
        }

    
        public override void callback(Asset pAsset, Instrument i, EXU pX)
        {

        }

    }
}
