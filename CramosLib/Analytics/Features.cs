using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Cramos
{
    public class Features
    {
        private Asset asset;

        public Features(Asset pAsset)
        {
            this.asset = pAsset;
        }

        public void setAsset(Asset pAsset)
        {
            this.asset = pAsset;
        }

        public enum Computed
        {    
            TRADEDELAY = 0,
            OBDELAY = 1,
            BUYPRICE = 2,
            SELLPRICE = 3,
            L_LIQS = 4,
            S_LIQS= 5,
            OBLOAD = 6,
            FFEES = 7,
            OPENINTERESTS = 8,
            SPREAD = 9,
            MARKPRICE = 10,
            INDEXPRICE = 11,
            BUYSIZE = 12,
            SELLSIZE = 13,
            MIDPRICE = 14,
            MICROPRICE = 15,
            MICROPRICE5 = 16,
            BIDVOLUME1P = 17,
            ASKVOLUME1P = 18,
            AVGBUYSLIPPAGE = 19,
            AVGSELLSLIPPAGE = 20,
            LINEARPRESSURE_5P = 21,
            LINEARPRESSURE_1P = 22,
            TRADEVOL = 23,
            TRADEPRICE = 24
        }

        public static Computed[] ALLCOMPUTED => System.Enum.GetValues(typeof(Computed)).Cast<Computed>().ToArray();

        public enum Metric
        {
           
        }

        public enum DailyCapture
        {
            // EMPTY
            //active_deposits PRO
            //withdrawal_transactions PRO
            //network_growth PRO

            rank, // daily
                  //    total_supply, // daily
            circulation, //daily

            // velocity, PRO
            daily_active_addresses, // daily

            //mvrv_usd PRO

            payments_count, // daily
            sentiment_volume_consumed_total, // daily
            percent_of_total_supply_on_exchanges, // daily 
            bitmex_perpetual_funding_rate,
            busd_bnb_funding_rates,
            price_daa_divergence,
            //     total_supply_in_profit PRO

        }

        public enum HourlyCapture
        {
            price_btc,
            //age_consumed, 
            network_profit_loss,
            //       balance_per_owner,

            // Social
            sentiment_positive_total,
            sentiment_negative_total,

            sentiment_balance_total,
            social_volume_total,
            social_dominance_total,

            // Exchanges
            exchange_balance,
            exchange_inflow,
            exchange_outflow,

            /*trader_balance,
            cex_balance,  PRO
            whale_cex_balance, PRO
            traders_cex_balance, PRO

            dex_balance, PRO       
            whale_dex_balance, PRO
            traders_dex_balance, PRO
            
            whale_balance,            
            defi_balance,
            deposit_balance,*/
            // transaction_volume
        }

        /*

public IEnumerable<long> id(Candles.RES x) => x == Candles.RES.TRADES ? this.dps.Select(x => x.id) : candles(x).Select(x => x.timeindex);

public IEnumerable<(long id, double value)> test => asset.history.datapoints.Select(x => (x.id, (double)x.id));

// Datapoints 
public IEnumerable<(long id, double value)> price => asset.history.datapoints.Select(x => (x.id, x.price));

// Candle stuff

public IEnumerable<(long id, double value)> open(Candles.RES x) => candles(x).Select(x => (x.timeindex, x.Open));

public IEnumerable<(long id, double value)> high(Candles.RES x) => candles(x).Select(x => (x.timeindex, x.High));
public IEnumerable<(long id, double value)> low(Candles.RES x) => candles(x).Select(x => (x.timeindex, x.Low));
public IEnumerable<(long id, double value)> close(Candles.RES x) => candles(x).Select(x => (x.timeindex, x.Close));
public IEnumerable<(long id, double value)> volume(Candles.RES x) => candles(x).Select(x => (x.timeindex, x.Volume));


//  public enum Computed
public IEnumerable<(long id, double value)> BUY_SELL_RATIO(Candles.RES x) => computed(x, MicroMetric.IDBUY_SELL_RATIO);


// public enum Metric
public IEnumerable<(long id, double value)> TRADES(Candles.RES x) => metrics(x, Features.Metric.TRADES);
public IEnumerable<(long id, double value)> BUYS(Candles.RES x) => metrics(x, Features.Metric.BUYS);
public IEnumerable<(long id, double value)> SELLS(Candles.RES x) => metrics(x, Features.Metric.SELLS);
public IEnumerable<(long id, double value)> LONG_LIQUIDATIONS(Candles.RES x) => metrics(x, Features.Metric.LONG_LIQUIDATIONS);
public IEnumerable<(long id, double value)> SHORT_LIQUIDATIONS(Candles.RES x) => metrics(x, Features.Metric.SHORT_LIQUIDATIONS);


// public enum DailyCapture
public IEnumerable<(long id, double value)> rank => captures(Features.DailyCapture.rank);
public IEnumerable<(long id, double value)> circulation => captures(Features.DailyCapture.circulation);
public IEnumerable<(long id, double value)> daily_active_addresses => captures(Features.DailyCapture.daily_active_addresses);
public IEnumerable<(long id, double value)> payments_count => captures(Features.DailyCapture.payments_count);
public IEnumerable<(long id, double value)> sentiment_volume_consumed_total => captures(Features.DailyCapture.sentiment_volume_consumed_total);
public IEnumerable<(long id, double value)> percent_of_total_supply_on_exchanges => captures(Features.DailyCapture.percent_of_total_supply_on_exchanges);
public IEnumerable<(long id, double value)> bitmex_perpetual_funding_rate => captures(Features.DailyCapture.bitmex_perpetual_funding_rate);
public IEnumerable<(long id, double value)> busd_bnb_funding_rates => captures(Features.DailyCapture.busd_bnb_funding_rates);
public IEnumerable<(long id, double value)> price_daa_divergence => captures(Features.DailyCapture.price_daa_divergence);

// public enum HourlyCapture
public IEnumerable<(long id, double value)> price_btc => captures(Features.HourlyCapture.price_btc);
public IEnumerable<(long id, double value)> network_profit_loss => captures(Features.HourlyCapture.network_profit_loss);
public IEnumerable<(long id, double value)> sentiment_positive_total => captures(Features.HourlyCapture.sentiment_positive_total);
public IEnumerable<(long id, double value)> sentiment_negative_total => captures(Features.HourlyCapture.sentiment_negative_total);
public IEnumerable<(long id, double value)> sentiment_balance_total => captures(Features.HourlyCapture.sentiment_balance_total);
public IEnumerable<(long id, double value)> social_volume_total => captures(Features.HourlyCapture.social_volume_total);
public IEnumerable<(long id, double value)> social_dominance_total => captures(Features.HourlyCapture.social_dominance_total);
public IEnumerable<(long id, double value)> exchange_balance => captures(Features.HourlyCapture.exchange_balance);
public IEnumerable<(long id, double value)> exchange_inflow => captures(Features.HourlyCapture.exchange_inflow);
public IEnumerable<(long id, double value)> exchange_outflow => captures(Features.HourlyCapture.exchange_outflow);





//----------------------------------------------------------------------------------
*/
        /*
        private RingBuffer<TradeUpdate> dps => asset.history.datapoints;
        private RingBuffer<Candle> c15s => candles(Candles.RES.I_15s);
        private RingBuffer<Candle> c1m => candles(Candles.RES.I_1m);
        private RingBuffer<Candle> c5m => candles(Candles.RES.I_5m);
        private RingBuffer<Candle> c1h => candles(Candles.RES.I_1h);
        private RingBuffer<Candle> c1d => candles(Candles.RES.I_1d);
      
        private RingBuffer<Candle> candles(Candles.RES x)
        {
            return asset.history.candles[(int)x].candles;
        }
  

        public IEnumerable<double> metrics(Candles.RES x, Features.Metric pMetric)
        {
            return candles(x).Select(x => x.captures[(int)pMetric] ?? 0);
        }

        public IEnumerable<double> captures(Features.HourlyCapture pCaptures)
        {
            return candles(Candles.RES.I_1h).Select(x => x.captures[(int)pCaptures] ?? 0);
        }


        public IEnumerable<double> captures(Features.DailyCapture pCaptures)
        {
            return candles(Candles.RES.I_1d).Select(x => x.captures[(int)pCaptures] ?? 0);
        }


        public IEnumerable<(long id, double value)> computed(Candles.RES x, Features.Computed pComputed)
        {
            return x == Candles.RES.TRADES ? dps.Select(x => (x.id, x.computed[(int)pComputed] ?? 0)) : candles(x).Select(x => (x.timeindex, x.captures[(int)pComputed] ?? 0));
        }
        */


        /// HELPERS ------------------------------------------------------
        
        public static int getIndicatorSize<T>() where T : struct
        {
            if (typeof(T).Equals(typeof(Features.Metric)))
            {
                if (metricSize.HasValue == false)
                    metricSize = Enum.GetValues(typeof(T)).Length;

                return metricSize.Value;
            }

            if (typeof(T).Equals(typeof(Features.DailyCapture)))
            {
                if (dailyCaptureSize.HasValue == false)
                    dailyCaptureSize = Enum.GetValues(typeof(T)).Length;

                return dailyCaptureSize.Value;
            }


            if (typeof(T).Equals(typeof(Features.HourlyCapture)))
            {
                if (hourlyCaptureSize.HasValue == false)
                    hourlyCaptureSize = Enum.GetValues(typeof(T)).Length;

                return hourlyCaptureSize.Value;
            }


            if (typeof(T).Equals(typeof(Features.Computed)))
            {
                if (computedSize.HasValue == false)
                    computedSize = Enum.GetValues(typeof(T)).Length;

                return computedSize.Value;
            }

            return 0;
        }

        public static int getIndicatorSize()
        {
            return Math.Max(getIndicatorSize<DailyCapture>(), getIndicatorSize<HourlyCapture>());
        }

        public static List<T> getAsList<T>() where T : struct
        {
            return Enum.GetValues(typeof(T)).Cast<T>().ToList();
        }
        /*
        public static float[] fixSizes(float[] pBuffer, int pLen)
        {
            if (pBuffer.Length == pLen)
                return pBuffer;

            var result = new float[pLen];

            Array.Copy(pBuffer, result, Math.Min(result.Length, pBuffer.Length));

            return result;
        }
        */
        private static int? computedSize;
        private static int? metricSize;
        private static int? dailyCaptureSize;
        private static int? hourlyCaptureSize;

    }
}
