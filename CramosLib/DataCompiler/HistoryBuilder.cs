using CryptoExchange.Net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class HistoryBuilder
    {
        private Asset asset;
        private List<EXU> queue;
        //     private Storage store => Cramos.get().mod<Storage>();
        private DateTimeOffset day;

        public HistoryBuilder(Asset pAsset, DateTimeOffset day)
        {
            this.asset = pAsset;
            this.queue = new List<EXU>(8192*32);
            this.day = day;
        }

        async public Task<Asset> execute(List<EXU> pDataPoints)
        {
            try
            {
                // this.asset.load(this.day.AddDays(-1));
                this.queue = pDataPoints;

                using (crono.start("CandleFactory"))
                {                    
                     this.asset.instrumentMng.loadDataPoints(this.queue);
                    /*
                    if (pushDataSet(this.asset, this.queue, day) == false) 
                        return null;*/
                }
            }
            catch (Exception e)
            {
                throw e;
            }
            return this.asset;
        }
         
    }
}