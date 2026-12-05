using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Cramos.Strategies.Models.Repository.Examples;

namespace Cramos.Strategies.Strategies.Repo
{

    public class TrendStrategy : RemotableStrategyLogic
    {
        public override IStrategy.FLAGS flags => IStrategy.FLAGS.WIPEPOSITIONS;
        public override EXU.TYPE feeds => EXU.TYPE.MOB;
        /*
        TopTrend tt;
        MicroMetricTrendModel tm;
        BTCTrend bt;
        OrderBookAnalyzer oa;
        FundingAnalyzer fa;
        */
        public TrendStrategy(Params pParameters) : base(pParameters, new AtomicTradingAgent())
        {

        }

        public override void init()
        {
            Cramos.get().setMute(false);
            // tt = this.allocateModel("TopTrends*", new TopTrend(64)) as TopTrend;
            /*   tm = this.allocateModel("Trend*", new TrendModel(64)) as TrendModel;
               bt = this.allocateModel("BTCTrend", new BTCTrend(64)) as BTCTrend;
               oa = this.allocateModel("OBAnalyzer", new OrderBookAnalyzer()) as OrderBookAnalyzer;
               fa = this.allocateModel("FundingA", new FundingAnalyzer()) as FundingAnalyzer;*/

        }

        public override void callback(Asset pAsset, Instrument i, EXU pUpdate)
        {

            //     var tmp = this.tm.result;
 
        }


    }
}
