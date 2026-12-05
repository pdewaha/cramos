using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    class TradeDesk
    {
        private Broker broker => Cramos.get().mod<Broker>();
        private static TradeDesk _instance;

        /*
        async public Task<Result> sellOrder(Asset pAsset, decimal pPrice, decimal pSize)
        {
            var result = await this.broker.placeOrder(pAsset, Position.DIRECTION.SHORT, ExchangeOrder.TYPE.MARKET, pPrice, null, pSize, null);

            return new Result(result!=null);
        }

        async protected Task<Result> open(Asset pAsset, double pPrice, double pGainPercent, double pLossPercent, double pUsdSize, Position.DIRECTION pDirection)
        {
            var direction = (pDirection == Position.DIRECTION.LONG ? 1 : -1);
            var profit = pPrice + (direction *(pPrice * pGainPercent));
            var stop = pPrice - (direction*(pPrice * pLossPercent));
            var size = pUsdSize / pPrice;

            if (pAsset.hasPosition())
                return new Result(false, "Asset already has position");

            var leverage = Cramos.get().mod<Accounting>().getAuthorativeAccountForAsset(pAsset.id).maxleverage;

            var position = new Position(Cramos.get().getRunID(), pAsset, pDirection, pPrice, profit, null, stop, size, leverage, ExchangeOrder.TYPE.MARKET, pAsset.getAccount());

            var result = this.broker.openPosition(pAsset, position);

            return new Result(result);
        }

        async public Task<Result> openShort(Asset pAsset, double pPrice, double pGainPercent, double pLossPercent, double pUsdSize)
        {
            return await this.open(pAsset, pPrice, pGainPercent, pLossPercent, pUsdSize, Position.DIRECTION.SHORT);
        }
        async public Task<Result> openLong(Asset pAsset, double pPrice, double pGainPercent, double pLossPercent, double pUsdSize)
        {
            return await this.open(pAsset, pPrice, pGainPercent, pLossPercent, pUsdSize, Position.DIRECTION.LONG);
        }

     
        public static TradeDesk get()
        {
            if (_instance == null)
                _instance = new TradeDesk();

            return _instance;
        }*/
    }
}
