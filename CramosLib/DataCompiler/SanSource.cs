using Newtonsoft.Json;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{

    // Available Metrics: https://api.santiment.net/graphiql?query=%7B%0A%20%20getAvailableMetrics%0A%7D


    class SanSource : DataSource
    {
        private SanAPI san;
        private bool foundDataYet;

        public SanSource(DataCompiler pDC) : base(pDC)
        {
            this.san = new SanAPI();
        }

        public override void reset()
        {
            base.reset();

            this.foundDataYet = false;
        }

        public override string checkError(Asset pAsset, DataFile pFile, DateTimeOffset pDate, DateTimeOffset? pSeriesStart)
        {
            foundDataYet = foundDataYet || (pFile.santiment != null && pFile.santiment.Count() > 0);

            if (pFile.santiment == null || pFile.santiment.Count == 0)
                return foundDataYet ? "Empty social " + pDate.Ago() : null;


            return null;
        }

        async public override Task<DataFile> compile(Asset pAsset, DateTimeOffset pDay)
        {
            var start = Utils.roundToDay(pDay);
            var stop = Utils.roundToDay(pDay).AddDays(1).AddMilliseconds(-1);

            var result = await this.san.get(pAsset, start, stop);
            if (result == null)
                return null;

            return new DataFile(pAsset)
            {
                santiment = result,
                minimum = pAsset.minimum,
                maximum = pAsset.maximum,
                earliest = result != null && result.Count() > 0 ? result.Min(x => x.date) : null,
                oldest = result != null && result.Count() > 0 ? result.Max(x => x.date) : null
            };
        }
    }
}
