
using Dapper;
using Newtonsoft.Json;
using Npgsql;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{/*
    public class DatasetLoader
    {
        public DateTimeOffset? lastLoaded;
        public DatasetLoader()
        {

        }
   
        public bool execute(List<Asset> pAssets, DateTimeOffset pStart, DateTimeOffset pStop, Action<double, long> pProgressCB, bool pNeedOrderBook)
        {
            var start = Utils.roundToDay(pStart);
            var stop = Utils.roundToDay(pStop);
            var length = (double)(stop - start).TotalDays;
            var haveData = false;
            var assets = pAssets;
            var counter = 1d;
            var datapoints = 0;

            using (crono.start("DatasetLoader"))
            {
                foreach (var asset in assets)
                    asset.history.Clear();

                do
                {                    

                    foreach (var asset in assets)
                    {
                        if (asset == null)
                            continue;

                        var when = Utils.roundToDay(start);
                        var datafile = Cramos.get().mod<Storage>().getDataFileFor(asset, when, Feed.ALL);

                        Log.console("Loading "+when);

                        if (datafile == null)
                            throw new Fail("Couldn't load data for (" + asset.fqsymbol + ") @ (" + start + ")");

                       // Log.debug("DISKSPOOLER", "Dataset for ("+asset.symbol+") contains trades ("+datafile?.rawtrades?.Count()+") tradelist ("+ datafile?.tradebuffer?.Count() + ") with candles ("+String.Join(", ", datafile.candles.Select(x=>x.Key.ToString()+"=>"+x.Value.Count()))+")");

                        if (datafile?.exus != null && datafile.exus.Count() > 0)
                        {


                            // TODO 
                            //asset.history.loadFromFile(datafile);

                            datapoints = (int)asset.history.getDepth(Candles.RES.DATAPOINTS);
                        }
                    }

                    lastLoaded = start;
                    start = start.AddDays(1);

                    if (pProgressCB != null)
                        pProgressCB(counter++ / length, datapoints);

                } while (haveData == false && stop > start);         
            }

            return haveData;
        }
        
        //public static bool loadDate(List<Asset> pAssets, DateTimeOffset pDate)
        //{
            //return new DatasetLoader().execute(pAssets, pDate.Date, pDate.AddDays(1).Date, null);
        //}
    }
*/
}
