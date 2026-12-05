using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public partial class Indicators
    {


        /// <summary>
        /// Identity outputs the input for verification purposes
        /// </summary>
    /*    public double[] Identity( int pLength, IEnumerable<double> pSelector)
        {
            for (var i = 0; i < pLength; i++)
            {
                this.result[0][pLength-i-1] = pSelector(this.features[i]);
                this.result[1][pLength-i-1] = pSelector(this.features[i]);
                this.result[2][pLength-i-1] = pSelector(this.features[i]);
                this.result[3][pLength-i-1] = pSelector(this.features[i]);
            }

            return this.result[0];
        }*/

        /// <summary>
        /// Detrended Price Oscillator - INDICATOR
        /// </summary>
        public double[] PriceOscillator(int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.dpo, pPeriod, pPeriod, Math.Max(pLength, pPeriod), pSelector);
        }

        /// <summary>
        /// Exponential Decay - MATH
        /// </summary>
        public double[] ExponentialDecay( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.edecay, pPeriod, pPeriod, pPeriod +Math.Max(pLength,1),  pSelector);
        }

        /// <summary>
        /// Forecast Oscillator - INDICATOR
        /// </summary>
        public double[] ForecastOscillator( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.fosc, pPeriod, pPeriod, pPeriod +Math.Max(pLength,1),  pSelector);
        }
        /// <summary>
        /// Linear Decay - MATH
        /// </summary>
        public double[] LinearDecay( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.decay, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Double Exponential Moving Average - Indicator
        /// </summary>
        public double[] DoubleExponentialMovingAverage( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.dema, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }


        /// <summary>
        /// Hull Moving Average - OVERLAY
        /// </summary>
        public double[] HullMovingAverage( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.hma, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Kaufman Adaptive Moving Average - OVERLAY
        /// </summary>
        public double[] KaufmanAdaptiveMovingAverage( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.kama, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }


        /// <summary>
        /// Lag - MATH
        /// </summary>
        public double[] Lag( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.lag, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }



        /// <summary>
        /// Chande Momentum Oscillator
        /// </summary>
        public double[] ChandeMomentumOscillator( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.cmo, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }


        /// <summary>
        /// Linear Regression - OVERLAY
        /// </summary>
        public double[] LinearRegression( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.linreg, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }


        /// <summary>
        /// Linear Regression Intercept - INDICATOR
        /// </summary>
        public double[] LinearRegressionIntercept( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.linregintercept, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Linear Regression Slope - INDICATOR
        /// </summary>
        public double[] LinearRegressionSlope( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.linregslope, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }


        /// <summary>
        /// Mean Deviation Over Period - MATH
        /// </summary>
        public double[] MeanDeviationOverPeriod( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.md, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }


        /// <summary>
        /// Momentum - Indicator
        /// </summary>
        public double[] Momentum( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.mom, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Rate of Change Ratio
        /// </summary>
        public double[] RocRatio( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.rocr, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        ///  Rate Of Change
        /// </summary>
        public double[] Roc( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.roc, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        ///  Relative Strength Index - Indiactor
        /// </summary>
        public double[] Rsi( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.rsi, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);        
        }
        /// <summary>
        /// Weighted Moving Average
        /// </summary>
        public double[] WeightedMovingAverage( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.wma, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Volume Weighted Moving Average
        /// </summary>
        public double[] VolumeWeightedMovingAverage( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.vwma, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Exponential Moving Average
        /// </summary>
        public double[] ema( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.ema, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Triangular Moving Average
        /// </summary>
        public double[] TriangularMovingAverage( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.trima, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }
        /// <summary>
        /// Triple Exponential Moving Average
        /// </summary>
        public double[] TripleExponentialMovingAverage( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.tema, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Vertical Horizontal Filter
        /// </summary>
        public double[] VerticalHorizontalFilter( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.vhf, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Trix - Indicator
        /// </summary>
        public double[] Trix( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.trix, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Standard Deviation Over Period - MATH
        /// </summary>
        public double[] StandardDeviationOverPeriod( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.stddev, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Standard Error Over Period - MATH
        /// </summary>
        public double[] StandardErrorOverPeriod( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.stderr, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /*

        /// <summary>
        /// Stochastic - Indicator
        /// </summary>
        public double[] Stochastic( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.stoch, pPeriod, pLength,  pSelector);
        }
        */

        /// <summary>
        /// Time Series Forecast - OVERLAY
        /// </summary>
        public double[] TimeSeriesForecast( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.tsf, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }



        /// <summary>
        /// Variance Over Period - MATH
        /// </summary>
        public double[] VarianceOverPeriod(int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.var, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }


        /// <summary>
        /// Annualized volatility - INDICATOR
        /// </summary>
        public double[] Volatility( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.volatility, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Wilders Smoothing - OVERLAY
        /// </summary>
        public double[] WildersSmoothing( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.wilders, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Zero-Lag Exponential Moving Average
        /// </summary>
        public double[] ZeroLagEMovingAverage( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.zlema, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }
        /// <summary>
        /// Simple Moving Average
        /// </summary>
        public double[] SimpleMovingAverage(int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.sma, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }

        /// <summary>
        /// Max
        /// </summary>
        public double[] Max( int pLength, int pPeriod, IEnumerable<double> pSelector)
        {
            return executeSimple(tinet.indicators.max, pPeriod, pPeriod, Math.Max(pLength, pPeriod),  pSelector);
        }


    }
}
