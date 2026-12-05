using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    class TradeSource : DataSource
    {

        private List<RawTrade> updates;
        private bool foundDataYet;

        public TradeSource(DataCompiler pDC) : base(pDC)
        {

        }

        public override void reset()
        {
            base.reset();

            this.foundDataYet = false;
        }

        public override string checkError(Asset pAsset, DataFile pFile, DateTimeOffset pDate, DateTimeOffset? pSeriesStart)
        {
            foundDataYet = foundDataYet || (pFile.trades!= null && pFile.trades.Count()>0);

            if (pFile.trades == null /*|| pFile.trades.Count == 0*/)
                return foundDataYet ? "Empty trades in TradeSource @ "+pDate+", "+pDate.Ago()+" days ago" : null;

            Counters.get().TradesCheck += pFile.trades.Count();
            //this.getCramos().mod<Counter>().Count("TradesCheck", pFile.trades.Count());

            return null;
        }

        async public override Task<DataFile> compile(Asset pAsset, DateTimeOffset pDay)
        {
            var exchange = this.getExchangeFor(pAsset);

            this.updates = await exchange.fetchTrades(pAsset, Utils.roundToDay(pDay), Utils.roundToDay(pDay).AddDays(1).AddMilliseconds(-1));        

            if (this.updates == null)
                return null;

            return new DataFile(pAsset) { 
                trades = this.updates, 
                minimum = pAsset.minimum,
                maximum = pAsset.maximum,
                earliest = this.updates.Count() > 0 ? this.updates.Min(x => x.datetime) : null, 
                oldest = this.updates.Count() > 0 ? this.updates.Max(x => x.datetime) :null 
            };
        }

        /*
        async public Task<DataFile> computeOn(DataFile pFile)
        {
            var buffer = new RingBuffer<TradeUpdate>(Settings.MIN_HISTORY_DATAPOINT_DEPTH);

            foreach (var item )

            return pFile;
        }
        */

        public List<RawTrade> get()
        {
            return this.updates;
        }
    }
}
