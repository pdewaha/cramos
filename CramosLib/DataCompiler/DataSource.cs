using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public abstract class DataSource
    {
        protected DataCompiler dc;

        public DataSource(DataCompiler pDC) {
            this.dc = pDC;
        }

        public virtual void reset()
        {

        }

        public Cramos getCramos()
        {
            return this.dc.getCramos();
        }

        public ExchangeClient getExchangeFor(Asset pAsset)
        {
            return this.getCramos().mod<Exchanges>().getExchangeFor(pAsset.getExchange());
        }

        public virtual DataFile upgrade(DataFile pDataFile)
        {
            return pDataFile;
        }

        public virtual bool isAvailable(DateTimeOffset pDay)
        {
            return true;
        }

        abstract public string checkError(Asset pAsset, DataFile pPath, DateTimeOffset pDate, DateTimeOffset? pSeriesStart);
        abstract public Task<DataFile> compile(Asset pAsset, DateTimeOffset pDay);
    }
}
