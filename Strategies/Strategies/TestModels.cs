using System;
using System.Collections.Generic;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using Cramos;

namespace Cramos.Strategies
{
    public class TestModels : RemotableStrategyLogic
    {
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS;
        public override EXU.TYPE feeds => Feed.ALL;

        public TestModels(Params pParameters) : base(pParameters, new AtomicTradingAgent())
        {

        }

        private IModel model;

        public override void init()
        {
            this.init();

           // this.model = this.allocateModel("TestModel", new MicroMetricTrendModel(MicroMetric.IDTRADEVOL)) as MicroMetricTrendModel;
        }


        public override void callback(Asset pAsset, Instrument i, EXU pUpdate)
        {
           
        }
        
    }
}
