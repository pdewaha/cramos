using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public partial class Indicators
    {

        private static (double, double, double)[] mapThree(double[][] pResult)
        {

            if (pResult == null || pResult[0] == null || pResult[1] == null || pResult[2] == null)
                return null;

            var result = new (double,double, double)[pResult[0].Length];

            for (var i = 0; i < pResult[0].Length; i++)
            {
                result[i].Item1 = pResult[0][i];
                result[i].Item2 = pResult[1][i];
                result[i].Item3 = pResult[2][i];
            }

            return result;
        }

        private static (double, double)[] mapTwo(double[][] pResult)
        {

            if (pResult == null || pResult[0] == null || pResult[1] == null)
                return null;

            var result = new (double, double)[pResult[0].Length];

            for (var i = 0; i < pResult[0].Length; i++)
            {
                result[i].Item1 = pResult[0][i];
                result[i].Item2 = pResult[1][i];
            }

            return result;
        }


        /// <summary>
        /// Bollinger Bands
        /// </summary>
        public (double lower, double middle, double upper)[] bbands(Asset pAsset, int pLength, int pPeriod, int pStdDev, IEnumerable<double> pSelector)
        {

            var result = this.executeMultiWithOptions(tinet.indicators.bbands, pPeriod, new double[] { pPeriod, pStdDev }, pLength, 3,  pSelector, null, null, null);

            return result != null ? mapThree(result) : null;
        }

        /*
        /// <summary>
        /// Aroon
        /// </summary>
        public (double down, double up)[] aroon(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {

            var result = this.executeMultiWithOptions(tinet.indicators.aroon, pPeriod, new double[] { pPeriod }, pLength, 2, x=>x.high(pRes), x=>x.low(pRes), null, null);

            return result != null ? mapTwo(result) : null;         
        }


        /// <summary>
        /// Directional Indicator
        /// </summary>
        public (double[] plus, double[] minus) DirectionalIndicator(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {

            var result = this.executeMultiWithOptions(tinet.indicators.di, pPeriod, new double[] { pPeriod }, pLength, 2, x => x.high(pRes), x => x.low(pRes), x=>x.close(pRes), null);

            return result != null ? (result[0], result[1]) : (null, null);
        
        }


        /// <summary>
        /// Directional Movement
        /// </summary>
        public (double plus, double minus)[] DirectionalMovement(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {

            var result = this.executeMultiWithOptions(tinet.indicators.dm, pPeriod, new double[] { pPeriod }, pLength, 2, x => x.high(pRes), x => x.low(pRes), null, null);

            return result != null ? mapTwo(result) : null;
           
        }


        /// <summary>
        /// Fisher Transform
        /// </summary>
        public (double fisher, double signal)[] FisherTransform(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {

            var result = this.executeMultiWithOptions(tinet.indicators.fisher, pPeriod, new double[] { pPeriod }, pLength, 2, x => x.high(pRes), x => x.low(pRes), null, null);

            return result != null ? mapTwo(result) : null;         
        }


        /// <summary>
        /// Moving Average Convergence/Divergence
        /// </summary>
        public (double[] macd, double[] signal, double[] histogram) Macd(Asset pAsset, int pLength,int pShortPeriod, int pLongPeriod, int pSignalPeriod,  Func<AssetFeatures, double> pSelector)
        {

            var result = this.executeMultiWithOptions(tinet.indicators.macd, pLongPeriod, new double[] { pShortPeriod, pLongPeriod, pSignalPeriod }, pLength, 3, pSelector,null, null, null);

            return result != null ? (result[0], result[1], result[2]) : (null, null, null);          
        }
    


        /// <summary>
        /// Mesa Sine Wave
        /// </summary>
        public (double sine, double lead)[] MesaSineWave(Asset pAsset, int pLength, int pPeriod, Func<AssetFeatures, double> pSelector)
        {


            var result = this.executeMultiWithOptions(tinet.indicators.msw, pPeriod, new double[] { pPeriod }, pLength, 2, pSelector, null, null, null);

            return result != null ? mapTwo(result) : null;
         
        }


        /// <summary>
        /// Stochastic Oscillator
        /// </summary>
        public (double k, double d)[] StochasticOscillator(Asset pAsset, int pLength, int pK_Period, int pK_SlowPeriod, int pD_Period, Candles.RES pRes)
        {

            var result = this.executeMultiWithOptions(tinet.indicators.macd, Math.Max(Math.Max(pK_Period, pK_SlowPeriod), pD_Period), new double[] { pK_Period, pK_SlowPeriod, pD_Period }, pLength, 2, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), null);

            return result != null ? mapTwo(result) : null;          
        }


        /// <summary>
        /// Accumulation/Distribution Line
        /// </summary>
        public double[] AccuDistLine(Asset pAsset, int pLength, Candles.RES pRes)
        {
            return executeMultiNoInput(tinet.indicators.ad, 1, pLength, x => x.high(pRes), x=>x.low(pRes), x=>x.close(pRes), x=>x.volume(pRes))?[0];
        }


        /// <summary>
        /// Awesome Oscillator
        /// </summary>
        public double[] AwesomeOscillator(Asset pAsset, int pLength, Candles.RES pRes)
        {
            return executeMultiNoInput(tinet.indicators.ao, 1, pLength, x => x.high(pRes),x => x.low(pRes), null, null)?[0];
        }



        /// <summary>
        /// Balance of Power
        /// </summary>
        public double[] BalanceOfPower(Asset pAsset, int pLength, Candles.RES pRes)
        {
            return executeMultiNoInput(tinet.indicators.bop, 1, pLength, x => x.open(pRes), x => x.high(pRes), x => x.low(pRes), x => x.close(pRes))?[0];
        }
        */


        /*
        /// <summary>
        /// CrossAny
        /// </summary>
        public double[] crossany(Asset pAsset, int pLength, Candles.RES pRes, Asset pAsset, Func<AssetFeatures, double> pFirstLine, Asset pAsset, Func<AssetFeatures, double> pSecondLine)
        {
         //   return executeMultiNoInput(tinet.indicators.crossany, pLength, pFirstLine, pSecondLine);
        }

        /// <summary>
        /// CrossOver
        /// </summary>
        public double[] crossover(Asset pAsset, int pLength, Candles.RES pRes, Asset pAsset, Func<AssetFeatures, double> pFirstLine, Asset pAsset, Func<AssetFeatures, double> pSecondLine)
        {
            return executeMultiNoInput(tinet.indicators.crossover, pLength, pFirstLine, pSecondLine);
        }
        */

        /*
        /// <summary>
        /// Ease of Movement
        /// </summary>
        public double[] easeOfMovement(Asset pAsset, int pLength, Candles.RES pRes)
        {
            return executeMultiNoInput(tinet.indicators.emv, 1, pLength, x => x.high(pRes), x => x.low(pRes), x => x.volume(pRes), null)?[0];
        
        }


        /// <summary>
        /// Market Facilitation Index
        /// </summary>
        public double[] marketFacilitationIndex(Asset pAsset, int pLength, Candles.RES pRes)
        {
            return executeMultiNoInput(tinet.indicators.mfi, 1, pLength, x => x.high(pRes), x => x.low(pRes), x => x.volume(pRes), null)?[0];

        }

        /// <summary>
        /// Negative Volume Index
        /// </summary>
        public double[] negativeVolumeIndex(Asset pAsset, int pLength, Candles.RES pRes)
        {
            return executeMultiNoInput(tinet.indicators.nvi, 1, pLength, x => x.close(pRes), x => x.volume(pRes), null, null)?[0];
        }

        /// <summary>
        /// On Balance Volume
        /// </summary>
        public double[] OnBalanceVolume(Asset pAsset, int pLength, Candles.RES pRes)
        {
            return executeMultiNoInput(tinet.indicators.obv, 1, pLength, x => x.close(pRes), x => x.volume(pRes), null, null)?[0];
        }


        /// <summary>
        /// Positive Volume Index
        /// </summary>
        public double[] PositiveVolumeIndex(Asset pAsset, int pLength, Candles.RES pRes)
        {
            return executeMultiNoInput(tinet.indicators.pvi, 1, pLength, x => x.close(pRes), x => x.volume(pRes), null, null)?[0];
        }

        /// <summary>
        /// TrueRange
        /// </summary>
        public double[] TrueRange(Asset pAsset, int pLength, Candles.RES pRes)
        {
            return executeMultiNoInput(tinet.indicators.tr, 1, pLength, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), null)?[0];
        }


        /// <summary>
        /// Williams Accumulation/Distribution
        /// </summary>
        public double[] williamsAccuDist(Asset pAsset, int pLength, Candles.RES pRes)
        {
            return executeMultiNoInput(tinet.indicators.wad, 1, pLength, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), null)?[0];
        }


        /// <summary>
        /// Accumulation Distribution Oscillator
        /// </summary>
        public double[] AccuDistriOscillator(Asset pAsset, int pLength, int pShortPeriod, int pLongPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.adosc, pLongPeriod, new double[] { pShortPeriod, pLongPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), x => x.volume(pRes))?[0];
        }




        /// <summary>
        /// Average Directional Movement Index
        /// </summary>
        public double[] AvgDirectionMovementIndex(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.adx, pPeriod, new double[] { pPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), null)?[0];
        }




        /// <summary>
        /// Absolute Price Oscillator
        /// </summary>
        public double[] AbsPriceOscillator(Asset pAsset, int pLength, int pShortPeriod, int pLongPeriod,  Func<AssetFeatures, double> pSelector)
        {
            return executeMultiWithOptions(tinet.indicators.apo, pLongPeriod, new double[] { pShortPeriod, pLongPeriod }, pLength, 1, pSelector, null, null, null)?[0];
        }




        /// <summary>
        /// Aroon Oscillator
        /// </summary>
        public double[] AroonOscillator(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.aroonosc, pPeriod, new double[] { pPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), null, null)?[0];
        }


        /// <summary>
        /// Average True Range
        /// </summary>
        public double[] AvgTrueRange(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.atr, pPeriod, new double[] { pPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), null)?[0];
        }

        /// <summary>
        /// Commodity Channel Index
        /// </summary>
        public double[] CommodityChannelIndex(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.cci, pPeriod, new double[] { pPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), null)?[0];
        }

        /// <summary>
        /// Chaikins Volatility
        /// </summary>
        public double[] ChaikinsVolatility(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.cvi, pPeriod, new double[] { pPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), null, null)?[0];
        }



        /// <summary>
        /// Directional Movement Index
        /// </summary>
        public double[] DirectionalMovementIndex(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.dx, pPeriod, new double[] { pPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), null)?[0];
        }


        /// <summary>
        /// Klinger Volume Oscillator
        /// </summary>
        public double[] KlingerVolumeOscillator(Asset pAsset, int pLength, int pShortPeriod, int pLongPeriod,  Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.kvo, pLongPeriod, new double[] { pShortPeriod, pLongPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), x => x.volume(pRes))?[0];
        }


        /// <summary>
        /// Mass Index
        /// </summary>
        public double[] MassIndex(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.mass, pPeriod, new double[] { pPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), null, null)?[0];
        }

        /// <summary>
        /// Money Flow Index
        /// </summary>
        public double[] MoneyFlowIndex(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.mfi, pPeriod, new double[] { pPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), x => x.volume(pRes))?[0];
        }

        /// <summary>
        /// Normalized Average True Range
        /// </summary>
        public double[] NormAvgTrueRange(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.natr, pPeriod, new double[] { pPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), null)?[0];
        }

        /// <summary>
        /// Percentage Price Oscillator
        /// </summary>
        public double[] PercentagePriceOscillator(Asset pAsset, int pLength, int pShortPeriod, int pLongPeriod,  Func<AssetFeatures, double> pSelector)
        {
            return executeMultiWithOptions(tinet.indicators.ppo, pLongPeriod, new double[] { pShortPeriod, pLongPeriod }, pLength, 1, pSelector, null, null, null)?[0];
        }

        /// <summary>
        /// Parabolic SAR
        /// </summary>
        public double[] ParabolicSAR(Asset pAsset, int pLength, double pAccelerationFactor, double pAccelerationFactorMaximum, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.psar, 1, new double[] { pAccelerationFactor, pAccelerationFactorMaximum }, pLength, 1, x => x.high(pRes), x => x.low(pRes), null, null)?[0];
        }


        /// <summary>
        /// QStick
        /// </summary>
        public double[] Qstick(Asset pAsset, int pLength, int pPeriod, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.qstick, pPeriod, new double[] { pPeriod }, pLength, 1, x => x.open(pRes), x => x.close(pRes), null, null)?[0];
        }

        /// <summary>
        /// Ultimate Oscillator
        /// </summary>
        public double[] UltimateOscillator(Asset pAsset, int pLength, int pShortPeriod, int pMediumPeriod, int pLongPeriod,  Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.ultosc, pLongPeriod, new double[] { pShortPeriod, pMediumPeriod, pLongPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), null)?[0];
        }
        
        /// <summary>
        /// Variable Index Dynamic Average
        /// </summary>
        public double[] VariableIndexDynamicAverage(Asset pAsset, int pLength, int pShortPeriod,  int pLongPeriod, double pAlpha,  Func<AssetFeatures, double> pSelector)
        {
            return executeMultiWithOptions(tinet.indicators.vidya, pLongPeriod, new double[] { pShortPeriod, pLongPeriod, pAlpha }, pLength, 1, pSelector, null, null, null)?[0];
        }

        /// <summary>
        /// Williams %R
        /// </summary>
        public double[] WilliamsR(Asset pAsset, int pLength, int pPeriod,  Func<AssetFeatures, double> pSelector, Candles.RES pRes)
        {
            return executeMultiWithOptions(tinet.indicators.willr, pLength, new double[] { pPeriod }, pLength, 1, x => x.high(pRes), x => x.low(pRes), x => x.close(pRes), null)?[0];
        }

        */
    }
}
