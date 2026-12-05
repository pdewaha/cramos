using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public static class SimulatedAccounts
    {

        public static List<Account> get(double pBudget, decimal pLeverage)
        {
            var result = new List<Account>();

            result.Add(spawnFor(ExchangeClient.EXCHANGE.BIS, pBudget, pLeverage));
            result.Add(spawnFor(ExchangeClient.EXCHANGE.BBS, pBudget, pLeverage));
            result.Add(spawnFor(ExchangeClient.EXCHANGE.BBF, pBudget, pLeverage));

            return result;            
        }

        private static Account spawnFor(ExchangeClient.EXCHANGE pE, double pBudget, decimal pLeverage)
        {

            return new Account(pE, Settings.STABLE_COIN, Settings.DEFAULT_ACCOUNT_KEY)
            {
                budget = (decimal)pBudget,
                free = (decimal)pBudget,
                maxleverage = (decimal)Settings.MAX_LEVERAGE,
                leverage = (decimal) pLeverage
            };
        }
    }
}
