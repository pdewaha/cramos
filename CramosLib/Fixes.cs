using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public static class Fixes
    {

        public static DateTimeOffset? getMinímum(Asset pAsset, DateTimeOffset? pDate)
        {

            /*
            var minDateFix = new string[] { "FB/USD", "AMD/USD", "AAPL/USD"};
            if (minDateFix.Contains(pAsset.symbol) && pAsset.getExchange().Equals(Exchange.EXCHANGE.FTX))
            {
                if (pDate.HasValue==false)
                    return null;

                var result = Utils.Max(pDate, new DateTimeOffset(2021, 01, 01, 0, 0, 0, TimeSpan.Zero)).Value;
                Log.info("FIXES", "Fixing minimum Date for asset (" + pAsset.fqsymbol + ") from (" + pDate.R() + ") to (" + result.R() + ")");
                return result;
            }
            */
            /*
            minDateFix = new string[] {  "AMD/USD" };
            if (minDateFix.Contains(pAsset.symbol) && pAsset.getExchange().Equals(Exchange.EXCHANGE.FTX))
            {
                if (pDate.HasValue == false)
                    return null;

                var result = Utils.Max(pDate, new DateTimeOffset(2022, 01, 01, 0, 0, 0, TimeSpan.Zero)).Value;
                Log.info("FIXES", "Fixing minimum Date for asset (" + pAsset.fqsymbol + ") from (" + pDate.R() + ") to (" + result.R() + ")");
                return result;
            }
            */

            return pDate;
        }
    }
}
