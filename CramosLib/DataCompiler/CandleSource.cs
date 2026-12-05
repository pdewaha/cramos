using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
/*
namespace Cramos
{
    class CandleSource : DataSource
    {
        private DateTimeOffset? dayStartIndex;

        private OBTracker obTracker;
        private DataFile obFile;
        //private DateTimeOffset? lastOBSync;
        private int obPointer;
        private DataFile lastDataFile;
        private DateTimeOffset? lastDataFileDate;
        public CandleSource(DataCompiler pDC) : base(pDC)
        {

        }

        public override void reset()
        {
            base.reset();
            this.dayStartIndex = null;
            this.obPointer = 0;
        }

        private bool spoolOrderBookTo(DateTimeOffset pTS, double pPrice)
        {
            //Konsole.info("spooling with target (" + pTS + ") (" + pTS.Ticks + ") with current gab ("+(pTS.Ticks- this.obFile.orderbook[this.obPointer].date.Ticks) +") with price ("+pPrice+")");

            if (pTS < this.obFile.startOB[obPointer].date || this.obFile.startOB.Count()<=this.obPointer) 
            {
                Counter.OrderBookCookingFails++;
                return false;
            }

            while (this.obPointer+1 < this.obFile.startOB.Count() && this.obFile.startOB[obPointer+1].date<=pTS)
            {
                this.obTracker.absorb(this.obFile.startOB[obPointer]);
                obPointer++;

            //    var t = this.obFile.orderbook[this.obPointer].date.Ticks;
            //    Konsole.info("Incremeted to (" + this.obFile.orderbook[this.obPointer].date + ") (" + t + ") as requested was ("+pTS.Ticks+"), gap now ("+(pTS.Ticks-t)+")");
                if (this.obPointer >= this.obFile.startOB.Count())
                    return false;
            }
                
        //    this.lastOBSync = pTS;

            return true;
        }

        async public override Task<DataFile> compile(Asset pAsset, DateTimeOffset pDay)
        {
            if (this.factory == null)
                this.factory = new CandleFactory(Cramos.get(), pAsset);

            this.obPointer = 0;

            DataFile previous = null;
            if (lastDataFile == null || lastDataFileDate.HasValue == false || pDay!=lastDataFileDate.Value)
                previous = this.getCramos().mod<Storage>().getDataFileFor<CandleSource>(pAsset, pDay.Yesterday());
            else
                previous = lastDataFile;

            var tradeFile = this.getCramos().mod<Storage>().getDataFileFor<TradeSource>(pAsset, pDay);

            this.obFile = this.getCramos().mod<Storage>().getDataFileFor<OBSource>(pAsset, pDay);

     //       var count = this.obFile.orderbook.Where(x => x.asks.Count()>100).Count();

            this.obTracker = (obFile != null) ? new OBTracker(pAsset) : null;

            if (tradeFile == null)
                throw new Fail("Couldn't load trade datafile for (" + pAsset.symbol + ") on (" + pDay + ")");

            Trade last = null;
            var trades = new List<Trade>();            
            foreach (var trade in tradeFile.trades.Select(x => x.ToNew(null)).TradeSort()) {
                if (last == null || trade.id != last.id)
                {
                    trades.Add(trade);
                    last = trade;
                }
            }

            if (this.obTracker != null)
            {
                foreach (var trade in trades)
                {
                    //Konsole.info("Trade (" + trade.price + ") id (" + trade.id + ") ts (" + trade.datetime + ") ticks ("+trade.datetime.Ticks+")");
                    if (spoolOrderBookTo(trade.datetime, trade.price))
                        trade.orderbook = this.obTracker.ToRawOB();
                }
            }

            Dictionary<int, Candles> candles = null;
            /*
            if (trades.Count == 0)
                throw new Exception("No trades in tradesource for asset (" + pAsset.symbol + ") on (" + pDay + "), (" + pDay.Ago() + ") days ago");
            */

            using (crono.start("CandleFactory"))
            {
                candles = this.factory.pushDataSet(trades, pDay);
                if (candles == null || candles.Count() == 0)
                    return null;                                
            }

            var ob = this.getCramos().mod<Storage>().getDataFileFor<OBSource>(pAsset, pDay);
            var san = this.getCramos().mod<Storage>().getDataFileFor<SanSource>(pAsset, pDay);
            var social = san != null && san.santiment != null && pAsset.slug != null;
            
            using (var c = crono.start("CandleSanMerge"))
            {
                if (social)
                {
                    if (san.santiment.Count() == 24)
                    {
                        var recentCandles = candles[(int)Candles.RES.I_1h].Values.Where(x => x.datetime >= pDay && Utils.roundToDay(x.datetime)==pDay);
                        foreach (Candle item in recentCandles)
                        {
                            var index = item.start.Hour;
                            if (san.santiment[index].hourly.Count() > 0)
                                Utils.MergeMetrics(item.captures, san.santiment[index].hourly.Select(x=>(float)x).ToArray());
                        }

                        recentCandles = candles[(int)Candles.RES.I_1d].Values.Where(x=>x.start == pDay);
                        foreach (Candle item in recentCandles)
                        {
                            if (san.santiment[0].daily != null && san.santiment[0].daily.Count() > 0)
                                Utils.MergeMetrics(item.captures, san.santiment[0].daily.Select(x=>(float)x).ToArray());
                        }
                    }
                }

              //  c.stopAndLog(true);
            }

            // -------------------------------------------------------

            var candleResult = new Dictionary<int, List<Candle>>();
            foreach (var res in Candles.getResolutions())
                candleResult[(int)res] = this.smartSort<Candle>(candles[(int)res].extractEnding(History.getSizeFor(res, Cramos.HISTORY_POLICY.STORAGE)).ToList());

            //var ctest = candleResult.Where(x => x.datetime < pDay).ToList();
            //var ttest = trades.Where(x => x.datetime < pDay).ToList();
            // -------------------------------------------------------

            var lowerMarginDate = pDay.Today().AddHours(-1);
            var finalTrades = pAsset.history.trades.getRawBuffer().Where(x=>x.datetime>=lowerMarginDate).TradeSort();

            var result = new DataFile(pAsset) {
                candles = candleResult,
                tradebuffer = finalTrades,
                maximum = pAsset.maximum,
                minimum = pAsset.minimum, //candles.Min(x => x.datetime),                
                earliest = previous?.earliest,
                oldest = finalTrades.Last().datetime,
                sequence = previous != null ? previous.sequence+1 : 0
            };

       //     var emptyOBs = finalTrades.Where(x => x.orderbook == null).Count();

            var error = this.checkError(pAsset, result, pDay, null);
            if (error != null)
                throw new Fail("Failed compiling data for (" + pAsset.symbol + ") for day (" + pDay + ") with (" + error + ") due to error ("+error+")");

            this.lastDataFile = result;
            this.lastDataFileDate = pDay;

            return result;
        }


    


        private List<T> smartSort<T>(List<T> pData) where T: Candle
        {
            if (pData == null || pData.Count < 3)
                return pData;

            if (pData[0].ID.ToLong() < pData[1].ID.ToLong())
                return pData.OrderBy(x => x.ID).ToList();

            return pData.Reverse<T>().OrderBy(x => x.ID).ToList();
        }

        public override string checkError(Asset pAsset, DataFile pFile, DateTimeOffset pDate, DateTimeOffset? pSeriesStart)
        {
            var strictActive = dayStartIndex.HasValue && pDate >= dayStartIndex.Value;

            var ago = pDate.Ago();

            if (pFile.tradebuffer == null/* || pFile.tradebuffer.Count == 0*/)
                return strictActive ? "Empty trades in CandleSource @ "+pDate : null;

            if (pFile.candles == null || pFile.candles.Count == 0)
                return strictActive ? "Empty candles data @"+pDate : null;

            if ((pFile.candles != null && pFile.candles[(int)Candles.RES.I_1d].Count() > 0) && dayStartIndex.HasValue == false)
                dayStartIndex = Utils.roundToDay(pFile.candles[(int)Candles.RES.I_1d].First().start.AddDays(1));

            if (pFile.tradebuffer.Count() > 2 && pFile.tradebuffer.First().sequence > pFile.tradebuffer.Last().sequence)
                return "Wrong order on trades, need to be sorted ascending";

            foreach (var res in Candles.getResolutions())
                if (pFile.candles[(int)res].Count() > 2 && pFile.candles[(int)res].First().timeindex > pFile.candles[(int)res].Last().timeindex)
                    return "Wrong order on candles, need to be sorted ascending";

            var previous = this.getCramos().mod<Storage>().getDataFileFor<CandleSource>(pAsset, pDate.AddDays(-1)); 

            if (previous != null && pFile.candles!=null && pFile.candles.Count() < previous.candles.Count())
                return "Less candles today than yesterday";

            /*
            if (previous != null && pFile.trades != null && pFile.trades.Count() < previous.trades.Count())
                return "Less trades today than yesterday";*/

            foreach (var resolution in Candles.getResolutions().OrderByDescending(x => (int)x))
            {
                var candles = pFile.candles[(int)resolution].Where(x => x.datetime >= pDate).OrderBy(x => x.timeindex);
                if (candles == null || candles.Count() == 0)
                    return "No candles (" + pDate + ") for resolution (" + resolution + "), (" + ago + ") days ago";

                Counters.get().CandleCheck += candles.Count();

//                this.getCramos().mod<Counter>().Count("CandleCheck", candles.Count());

                var min = candles.Min(x => x.timeindex);
                var max = candles.Max(x => x.timeindex) + (double)resolution;

                var count = candles.Count();
                var candleCount = (Utils.roundToDay(pDate).AddDays(1) - Utils.roundToDay(pDate)).TotalSeconds / (double)resolution;
                //var candleCount = (((double)max - (double)min) / (double)resolution);

                Candle lastCandle = null;
                foreach (var candle in candles)
                {
                    if (candle.isValid() == false)
                        return "Incoherence on (" + pAsset.symbol + ") for resolution (" + resolution + ") @ (" + candle.start + ") with timeindex (" + candle.timeindex + "), (" + ago + ") days ago, with O(" + candle.Open + ") H(" + candle.High + ") L(" + candle.Low + ") C (" + candle.Close + ")";

                    if (lastCandle != null && lastCandle.timeindex + lastCandle.resolution != candle.timeindex)
                        return "Discontinuity on (" + pAsset.symbol + ") for resolution (" + resolution + ") @ (" + candle.start + ") with timeindex (" + candle.timeindex + "), (" + ago + ") days ago, Open did not correspond to close of previous candle";

                    if (lastCandle != null && candle.Open != lastCandle.Close)
                        return "Incoherence on (" + pAsset.symbol + ") for resolution (" + resolution + ") @ (" + candle.start + ") with timeindex (" + candle.timeindex + "), (" + ago + ") days ago, Open ("+candle.Open+") did not correspond to close ("+lastCandle.Close+") of previous candle ("+lastCandle.timeindex+")";

                    lastCandle = candle;
                }

                if (strictActive && candleCount != count)
                {
                    if (true)
                    {
                        var i = min;
                        Candle last = null;
                        foreach (var candle in candles.OrderBy(x => x.timeindex))
                        {
                            if (candle.timeindex > i)
                                throw new Fail("Not enough candles on ("+pAsset.symbol+") with (" + count + ") vs expected (" + candleCount + ") for resolution (" + resolution + "), (" + ago + ") days ago , error starting at (" + i + ")");
                            
                            i += (int)resolution;
                            last = candle;
                        }
                    }

                    var list = candles.Select(x => x.start).ToArray();
                    throw new Fail("Not enough candles on (" + pAsset.symbol + ") Not enough candles (" + count + ") vs expected (" + candleCount + ") for resolution (" + resolution + "), (" + ago + ") days");
                }
            }



            var checkCandles = pFile.candles.ToDictionary(x => x.Key, x => new Candles(pAsset.id, (Candles.RES)x.Key, null, History.getSizeFor((Candles.RES)x.Key), x.Value));

            if (pSeriesStart.HasValue && Math.Abs((pSeriesStart.Value-pDate).TotalDays) > Settings.MIN_DEPTH_FOR_DEPTH_CHECK && History.checkForCompleteness(pAsset, pFile.tradebuffer, checkCandles, false,  false) ==false)
                return "Completness check failed on (" + pAsset.symbol + ") at (" + pDate.R() + "), (" + pDate.Ago() + ") ago, starting series at (" + pSeriesStart.R() + ")";

            return null;
        }


    }
}
