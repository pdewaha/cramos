using Google.Protobuf;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Cramos.Candles;

namespace Cramos
{

    abstract public partial class StrategyTraits : UniqueAssetStrategy
    {
        //-- DATA ----------------------------------------------------------

        //public EXU currentTrade => this.asset.history.last;
        /*
        public Candle currentCandle(Candles.RES pRes) => this.asset.features[0].currentCandle(pRes);

        public Candle closedCandle(Candles.RES pRes) => this.asset.features.shifted[0].currentCandle(pRes);

        public Asset get(string pSymbol) => Cramos.get().getAssets().get(pSymbol);

        */

        protected bool isOver(decimal pThreshold) => this.asset.price > pThreshold;
        protected bool isBelow(decimal pThreshold) => this.asset.price < pThreshold;

        //-- OTHER -------------------------------------------------------
        public int random => Cramos.get().getRandom();

        //-- TRADING -------------------------------------------------------
        public bool haveOpenOrders => this.agent.hasOpenOrders();
        public bool haveOpenMarketOrders => this.agent.hasOpenOrders();
        protected bool haveLongPosition => this.position._long.size != 0;
        protected bool haveShortPosition => this.position._short.size != 0;
        public bool isBusy => this.agent.isBusy;



        //------------------------------------------------------------------
        public StrategyTraits() : base() { }
        public StrategyTraits(Params pParams, BrokerAgent pAgent=null) : base(pParams, pAgent) { }       
    }
}
