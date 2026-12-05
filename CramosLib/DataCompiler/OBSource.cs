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


    class OBSource : DataSource
    {
        private TardisAPI tdev;
        private bool foundDataYet;
        private static DateTimeOffset minDate = new DateTimeOffset(2022, 2, 17, 0, 0, 0, TimeSpan.Zero);
        public OBSource(DataCompiler pDC) : base(pDC)
        {
            //this.tdev = new TardisAPI();
        }

        public override void reset()
        {
            base.reset();

            this.foundDataYet = false;
        }

        public override string checkError(Asset pAsset, DataFile pFile, DateTimeOffset pDate, DateTimeOffset? pSeriesStart)
        {
            if (pDate < minDate)
                return null;

            foundDataYet = foundDataYet || (pFile.startOB != null && pFile.startOB.Count() > 0);

            if (pFile.startOB == null || pFile.startOB.Count == 0)
                return foundDataYet ? "Empty orderbooks "+pDate.Ago() : null;


            return null;
        }

        public override bool isAvailable(DateTimeOffset pDay)
        {
            return pDay >= minDate;
        }

        async public override Task<DataFile> compile(Asset pAsset, DateTimeOffset pDay)
        {/*
            var start = Utils.roundToDay(pDay);
            var stop = Utils.roundToDay(pDay).AddDays(1).AddMilliseconds(-1);

           // List<OBUpdate> result = new List<OBUpdate>();

            if (this.isAvailable(start)==false)
                return null;

            var result = await this.tdev.get(pAsset, start, stop);
            if (result == null)
                return null;

            var count = result.Where(x => x.asks.Count() > 100).Count();

            return new DataFile(pAsset) {
                orderbook = result,
                minimum = pAsset.minimum,
                maximum = pAsset.maximum,
                earliest = result!=null && result.Count()>0     ?  result.Min(x => x.date) : null,
                oldest = result != null && result.Count() > 0   ?  result.Max(x => x.date) : null
            };
            */

            return null;
        }
    }
}
