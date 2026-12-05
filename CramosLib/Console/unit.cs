using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class unit : Command
    {

        async public Task<bool> bybit()
        {
            try
            {
                var asset = this.mod<AssetLoader>().loadAsset(ExchangeClient.EXCHANGE.BBF, "FTMUSDT");
                
                await this.mod<Accounting>().start();
                await this.mod<Accounting>().Synchronize();
                

                var exch = asset.getExchangeClient();
                await exch.subscribeToUpdates();


                Log.debug("UNIT", "Ping");

                await exch.ping();

                Log.debug("UNIT", "Placing market order");

                var orderM = await exch.placeOrderFor(asset, ExchangeOrder.SIDE.LONG, ExchangeOrder.DIRECTION.OPEN, ExchangeOrder.TYPE.MARKET, 16110, 0.05m, null, ExchangeOrder.FLAGS.EMPTY, 16800, 15000);


                return true;

                Log.debug("UNIT", "Placing limit order");

                var orderL = await exch.placeOrderFor(asset, ExchangeOrder.SIDE.LONG, ExchangeOrder.DIRECTION.OPEN, ExchangeOrder.TYPE.LIMIT, 16110, 0.05m, null, ExchangeOrder.FLAGS.EMPTY);

                Log.debug("UNIT", "Open orders");


                 /// TODOO, neeed to filter closed ons here
                var orders = await exch.getOpenOrders();

                Log.debug("UNIT", "Cancel one order");

              //  var cancelOrder = await exch.cancelOrder(asset.symbol, orderL.id);

                Log.debug("UNIT", "CancelAllOrders");

                var cancelAllOrders = await exch.cancelAllOrders();


                Log.debug("UNIT", "Account info");

                var account = await exch.getAccountInformation();

                //Log.debug("UNIT", "Open positions");

             //   var positions = await exch.getOpenPositions();


                Log.debug("UNIT", "Sell all positions");

                var sellAll = await exch.sellAllPositions();


                Log.debug("UNIT", "Opening TPSL placeOrder");

                var ordertpsl = await exch.placeOrderFor(asset, ExchangeOrder.SIDE.LONG, ExchangeOrder.DIRECTION.OPEN, ExchangeOrder.TYPE.LIMIT, 16110, 0.05m, null, ExchangeOrder.FLAGS.EMPTY, 16150, 16000);

                

                return true;
            } catch (Exception e)
            {
                Log.error("BYBIT", "Exception: " + e.Message, e);
            }

            return false;
        }
   }
}