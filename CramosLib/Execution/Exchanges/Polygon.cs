using Cramos.Commands;
using ICSharpCode.SharpZipLib.Checksum;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Terminal.Gui;



// https://github.com/Polygon-io/client-examples/blob/master/websockets/cs/example.cs

namespace Cramos
{


    public class Polygon : ExchangeClient
    {
        public override EXU.TYPE feeds => EXU.TYPE.MBP1 | EXU.TYPE.STATISTICS | EXU.TYPE.MOB | EXU.TYPE.TRADE;
        public override Asset.TYPE flags => Asset.TYPE.EMPTY;
        private string account;
        public static int socketCount;
        public string keyIdentifier;
        private ExchangeQueue queue;

        public Polygon(Cramos pCramos) : base(pCramos)
        {
            //this.eq = new ExchangeQueue(this);
        }


         
        async public override Task<List<Asset>> fetchAssets(Assets pAssets)
        {
            throw new NotImplementedException();
        }

   
        public override Task speedTest()
        {
            throw new NotImplementedException();
        } 

        async public override Task<bool> cancelAllOrders()
        {
            return true;
        }

        async public override Task<bool> cancelAllOrders(string pSymbol)
        {
            return true;
        }

        async public override Task<bool> close()
        {
            return true;
        }


        async public override Task<List<Account>> getAccountInformation()
        {
            return new List<Account>() { new Account() };
        }
        /*
        async public override Task<decimal> getAvailableBalance()
        {
            return 0;
        }
        */
        async public override Task<DateTimeOffset?> getServerTime()
        {
            throw new NotImplementedException();
        }


        async public override Task ping()
        {
        }

        async public override Task<bool> placeOrderFor(Asset pAsset, ExchangeOrder.SIDE pSide, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal pSize, decimal? pTrailingStop, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pImmediateTP = null, decimal? pImmediateSL = null, string pReservedID=null)
        {
            return false;
        }

        async public override Task<bool> sellAllPositions(string pAsset=null)
        {
            return true;
        }


        async public override Task<bool> setLeverage(double pLeverage)
        {
            return true;
        }



        async public override Task<int?> subscribeToUpdates()
        {
            return 0;
        }

        async public override Task<bool> unsubscribeUpdates(int pSubscriptionId)
        {
            return true;
        }
        /*
        async public override Task<List<(string account, string symbol, Decimal size, Decimal cost)>> getOpenPositions()
        {
            return new List<(string accoung, string symbol, Decimal size, Decimal cost)>();
        }
        */
        async public override Task<bool> cancelOrder(string pSyymbol, Guid pRID)
        {
            //throw new NotImplementedException();
            return true;
        }

        async public override Task<ExchangeOrder> modifyOrder(ExchangeOrder pOrder, decimal? pPrice_OR_Trailing, decimal? pSize)
        {
            //throw new NotImplementedException();
            return null;
        }

        public override Task<List<ExchangeOrder>> getOpenOrders(string pSymbol = null)
        {
            throw new NotImplementedException();
        }

        public override string getName()
        {
            return null;
        }

        public override void setDetailedLogging(string pCategory)
        {
            throw new NotImplementedException();
        }
    }
}
