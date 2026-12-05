using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public static class LabelingClasses
    {
        public static double labelClassifier(double pMeasure, double pCutOff, string[] pClasses)
        {
            // Class mapping is complicated, can't do regel of tri, as you need, and max maybe insane high.
            // May class A within expected range, above expected range.

            if (double.IsNaN(pMeasure))
                return 0;

            var semiLength = (pClasses.Length - 1) / 2d;
            var direction = ((pMeasure > 0d) ? 1d : -1d);

            //Math.Min(Math.Abs(measure), semiLength))) +semiLength;

            if (pMeasure == 0)
                return semiLength;

            return (direction * (Math.Abs(pMeasure) >= pCutOff ? 2 : 1)) + semiLength;
        }

        public static float minGain(double pMeasure, double pResolution, string[] pClasses)
        {
            if (double.IsNaN(pMeasure))
                return 0;

            var semiLength = (pClasses.Length - 1) / 2d;
            var direction = ((pMeasure > 0d) ? 1d : -1d);
            var target = Math.Min(Math.Floor(Math.Abs(pMeasure) / pResolution), semiLength);

            return (float)  ((target * direction)+semiLength);
            /*
            if (pMeasure == 0)
                return semiLength;

            return (direction * (Math.Abs(pMeasure) >= pResolution ? 2 : 0)) + semiLength;*/
        }
    }
}

