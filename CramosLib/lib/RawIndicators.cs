using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public static class RawIndicators
    {

        private static double[] emptyOptions = new double[4] { 0, 0, 0, 0 };
     
        /*
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double[][] executeMultiNoInput(tinet.indicator pIndicator, int pPeriod, int pLength, Asset pAsset, Func<AssetFeatures, double> pInput1, Func<AssetFeatures, double> pInput2, Func<AssetFeatures, double> pInput3, Func<AssetFeatures, double> pInput4)
        {
            return this.executeMultiWithOptions(pIndicator, pPeriod, emptyOptions, pLength, 1, pAsset, pInput1, pInput2, pInput3, pInput4);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual double[][] executeMultiWithOptions(tinet.indicator pIndicator, int pPeriod, double[] pOptions, int pLength, int pExpectedOutputRows, Asset pAsset, Func<AssetFeatures, double> pInput1, Func<AssetFeatures, double> pInput2, Func<AssetFeatures, double> pInput3, Func<AssetFeatures, double> pInput4)
        {
            return this.execute(pIndicator, pLength, pOptions, pExpectedOutputRows, pAsset, pInput1, pInput2, pInput3, pInput4);
        }
        */
        public static double[] executeSimple(tinet.indicator pIndicator, double pOption, int pLength, IEnumerable<double> pSelector)
        {
            return execute(pIndicator, pLength, new double[] { pOption }, 1, pSelector/*, null, null, null*/)?[0];
        }
        
        // Newest Item last, not so on the other side
        private static double[][] execute(tinet.indicator pIndicator, int pLength, double[] pOptions, int? pOutputRows, IEnumerable<double> pSelector1/*, Func<AssetFeatures, double> pInput2 = null, Func<AssetFeatures, double> pInput3 = null, Func<AssetFeatures, double> pInput4 = null*/)
        {
            var output_length = pLength - Math.Max(pIndicator.start(pOptions), 0);
            var inputs = new double[][] { new double[pLength], null, null, null }; /*, pInput2 != null ? new double[pLength] : null, pInput3 != null ? new double[pLength] : null, pInput4 != null ? new double[pLength] : null };*/
            var result = new double[][] { new double[output_length], null, null, null };

            try
            {

                inputs[0] = pSelector1.ToArray();
                /*
                for (int j = 0, i = pLength - 1; i >= 0; i--, j++)
                {
                    
/*
                    if (pInput2 != null)
                    {
                        inputs[1][i] = pInput2(pAsset.features[j]);
 

                        if (pInput3 != null)
                        {
                            inputs[2][i] = pInput3(pAsset.features[j]);
 

                            if (pInput4 != null)
                            {
                                inputs[3][i] = pInput4(pAsset.features[j]);
 
                            }
                        }
                    }*/
//                }

                for (var i = 1; i < (pOutputRows ?? 4); i++)
                    result[i] = new double[output_length];

                if (pIndicator.run(pLength, inputs, pOptions, result) != 0)
                    return null;

                return result;

            }
            catch (NonData e)
            {
                throw;
            }
            catch (Exception e)
            {
                Log.console("Exception in indicators (" + e.Message + ")");
            }

            return null;
        }
        /*
        private double[][] returnNaNs(int pLength, int pCols)
        {
            var result = new double[][] { new double[pLength], new double[pLength], new double[pLength], new double[pLength] };

            for (var i = 0; i < pLength; i++)
                for (var k = 0; k < pCols; k++)
                    result[k][i] = double.NaN;

            return result;
        }*/

    }
}
