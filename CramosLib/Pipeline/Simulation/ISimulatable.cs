using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public interface ISimulatable
    {
        //public void decide(Asset pA, string pPrediction, double pCertainty, ScanExchangeSimulator pExchange);
        public void decide(Asset pA, double pPrediction, double pCertainty, ExchangeSimulator pExchange);
    }
}
