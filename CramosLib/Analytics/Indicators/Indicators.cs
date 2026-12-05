using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public partial class Indicators
    {

        private static double[] emptyOptions = new double[4] { 0, 0, 0, 0 };

        public Indicators()
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double[][] executeMultiNoInput(tinet.indicator pIndicator, int pPeriod, int pLength, IEnumerable<double> pInput1, IEnumerable<double> pInput2, IEnumerable<double> pInput3, IEnumerable<double> pInput4)
        {
            return this.executeMultiWithOptions(pIndicator, pPeriod, emptyOptions, pLength, 1, pInput1, pInput2, pInput3, pInput4);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual double[][] executeMultiWithOptions(tinet.indicator pIndicator, int pPeriod, double[] pOptions, int pLength, int pExpectedOutputRows, IEnumerable<double> pInput1, IEnumerable<double> pInput2, IEnumerable<double> pInput3, IEnumerable<double> pInput4)
        {
            return this.execute(pIndicator, pLength, pOptions, pExpectedOutputRows, pInput1, pInput2, pInput3, pInput4);
        }

        public virtual double[] executeSimple(tinet.indicator pIndicator, int pPeriod, double pOption, int pLength, IEnumerable<double> pInput1)
        {
            return this.execute(pIndicator, pLength, new double[] { pOption }, 1, pInput1, null, null, null)?[0];
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private double[] copyFromEnum(IEnumerator<double> pNum, int pLen)
        {
         //   pNum.Reset();
            var output = new double[pLen];
            int i = pLen;

            while (pNum.MoveNext() && i >0)
                output[--i] = pNum.Current;

         //   pNum.Reset();
            return output;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double[][] execute(tinet.indicator pIndicator, int pLength, double[] pOptions, int? pOutputRows, IEnumerable<double> pInput1, IEnumerable<double> pInput2, IEnumerable<double> pInput3, IEnumerable<double> pInput4)
        {
            var output_length = pLength - Math.Max(pIndicator.start(pOptions),0);
            var inputs = new double[][] { null, null, null, null };
            var result = new double[][] { new double[output_length], null, null, null };

            try
            {
                inputs[0] = copyFromEnum(pInput1.GetEnumerator(), pLength);

                if (pInput2!=null)
                    inputs[1] = copyFromEnum(pInput2.GetEnumerator(), pLength);

                if (pInput3 != null)
                    inputs[2] = copyFromEnum(pInput3.GetEnumerator(), pLength);
                
                if (pInput4 != null)
                    inputs[3] = copyFromEnum(pInput4.GetEnumerator(), pLength);
                
                
                for (var i = 1; i < (pOutputRows ?? 4); i++)
                    result[i] = new double[output_length];

              //  Log.console("IN"+string.Join(',', inputs[0]));

                if (pIndicator.run(pLength, inputs, pOptions, result) != 0)
                    return null;
                /*
                Log.console("OUT "+string.Join(',', result[0].Select(x => x.R(3))));
                Log.console("");
                */

                Utils.ReverseArray(result[0]);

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

        private double[][] returnNaNs(int pLength, int pCols)
        {
            var result = new double[][] { new double[pLength], new double[pLength], new double[pLength], new double[pLength] };

            for (var i = 0; i < pLength; i++)
                for (var k = 0; k < pCols; k++)
                    result[k][i] = double.NaN;

            return result;
        }
    }
}
