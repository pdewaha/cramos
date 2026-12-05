using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class PositionWatchdog
    {
        private Trader trader;
        private Cramos cramos;

        public PositionWatchdog(Cramos pCramos, Trader pTrader)        
        {
            this.cramos = pCramos;
            this.trader = pTrader;
        }

        public void init()
        {
            //this.cramos.mod<Cron>().add(Cron.INTERVAL.Minute, this.verify, "PositionWatchDog");
        }

        public bool verify()
        {
            /*var success = 0;
            var fails = 0;
            var checks = 0;

            foreach (var exch in this.cramos.mod<Exchanges>().getExchanges())
            {
                var exchangePositions = exch.Value.getOpenPositions().GetAwaiter().GetResult();
                foreach (var position in exchangePositions)
                {
                    if (this.analyse(position.symbol, position.size, position.cost))
                        success++;
                    else
                        fails++;

                    checks++;
                }

                var localPositions = this.cramos.getAssets().getSelected().Where(x => x.hasPosition() && x.position.isOpen()).ToList();

                foreach (var asset in localPositions)
                {
                    if (exchangePositions.Where(x => x.symbol.match(asset.symbol)).Count() == 0)
                    {
                        fails++;

                        Log.warning("WATCHDOG", "Found local position on (" + asset.fqsymbol + ") which doesn't exist on server");
                    }
                    else 
                        success++;

                    checks++;
                }
            }
            
            if (fails>0 || success > 0)
            {
                Log.debug("WATCHDOG", "Executed ("+checks+") checks with ("+success+") successes, with ("+fails+") fails");
            }

            return checks == 0 || fails == 0;*/

            return true;
        }
        /*
        private bool analyse(string pSymbol, Decimal pSize, Decimal pCost)
        {
            var asset = this.cramos.getAsset(pSymbol);
            if (asset == null)
            {
                Log.warning("WATCHDOG", "Asset (" + pSymbol + ") has exchange position, but couldn't be looked up");
                return false;
            }


            if (this.cramos.db.getPosition(asset) == null)
            {
                Log.warning("WATCHDOG", "Asset (" + pSymbol + ") has exchange position, local db has no position for asset");
                return false;
            }

            if (asset.hasPosition() == false)
            {
                Log.warning("WATCHDOG", "Asset (" + pSymbol + ") has exchange position, local asset has no position");
                return false;
            }

            if (asset.position.isFinished())
            {
                Log.warning("WATCHDOG", "Asset (" + pSymbol + ") has exchange position, but local version is finished");
                return false;
            }

            if (asset.position.size.HasValue==false || ((Decimal)asset.position.size.Value !=pSize))
            {
                Log.warning("WATCHDOG", "Asset (" + pSymbol + ") has exchange position with different size, exchange ("+pSize+") vs local ("+asset.position.size.Value+")");
                return false;
            }

            return true;
        }*/
    }
}
