using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    abstract public partial class StrategyTraits : UniqueAssetStrategy
    {
       
        //------------------------------------------------------------------
        protected bool haveBudgetFor(Decimal pSize)
        {
            var cost = this.asset.price * pSize / this.parms.leverage;

            if (Cramos.get().mod<Accounting>().getRunnerFreeBudget() > cost * (decimal)Cramos.get().config.freeBudgetSafetyMargin)
                return true;

            Counters.get().BudgetLimitation++;

            if (Cramos.get().isMute() == false)
            {
                var balance = Cramos.get().mod<Accounting>().getFreeBudgetFor(this.asset);
                Log.debug("EVAL", "Position discarded due to insufficient balance (" + balance + ")");
            }

            return false;
        }

        //------------------------------------------------------------------
    }
}
