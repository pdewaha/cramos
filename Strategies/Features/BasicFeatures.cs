using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Strategies
{
    public class BasicFeatures : FeatureContainer
    {

        private Random rnd;

        public BasicFeatures()
        {
             this.rnd = new Random();
        }
         
        [Feature()]
        public double random => ((double) rnd.Next(0, 100)) / 100d;

        public override void receiveFeed(Asset pAsset, Instrument i, EXU pUpdate)
        {   
        }

       // public override List<FeatureServiceEntry> getFeatures(string pPrefix, int pDepth, bool pHidden) => FeatureHelper.getFeatures(this, pPrefix, pDepth, pHidden);
    }
}
