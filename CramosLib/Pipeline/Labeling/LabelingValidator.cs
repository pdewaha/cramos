using MathNet.Numerics;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static Cramos.Commands.test;
using static Cramos.IPrediction;
using static TorchSharp.torch.utils;

namespace Cramos
{
    public static class LabelingValidator
    {
        private static int neutralLabel = 1;
        private static bool useTimeout = true;

        private static int hits, misses, ignored, size, crossfalses, voidpredictions;
        private static float falses, probes;

        public static double validate(FeatureDataSet pDS, double pTimewindow, double pThreshold = 0d, double pMinGain=1d)
        {
            var data = pDS.datapoints;
            var timeout = (int)pTimewindow;

            hits = 0;
            misses = 0;
            ignored = 0;
            size = 0;
            falses = 0;
            crossfalses = 0;
            voidpredictions = 0;
            probes = 0;

            for (long i = 0; i < data.Count; i++)
            {
                if (data[i].trainingdata > 0)
                    continue;

                size++;

                var prediction = data[i].label.prediction - neutralLabel;
                var label = data[i].label.label - neutralLabel;
                var gain = data[i].label.gain;
                var price = data[i].tickedprice;
                var ts = data[i].ts;

                // only test predictions which are above threshold
                if (data[i].label.certainty < pThreshold)
                {
                    ignored++;
                    continue;
                } 

                var r = getGain(i, timeout, pDS, prediction, price, ts);

                //var llabel = LabelingTools.labelClassifier(r.gain);

                var testAll = true;

                if (prediction != 0 || testAll)
                {

                    probes++;

                    if (r.gain == 0)
                        voidpredictions++;

                    if (r.gain.EqualsDirection(gain) == false)
                    {

                        /*
                        Log.console("Failed matching gains, with original distance (" + data[i].distance +") and validated distance ("+r.distance+")");

                        getGain(i, timeout, pDS, prediction, price, ts, true);
                    */
                        falses++;

                        continue;
                    }

                    if (r.crossover && data[i].label.label != neutralLabel)
                    {

                    }


                    if (r.crossover && data[i].label.crossovers == 0)
                    {
                        crossfalses++;

                        Log.console("Failed matching crossovers, with original distance (" + data[i].label.duration + ") and validated distance (" + r.distance + ")");

                        //getGain(i, timeout, pDS, prediction, price, ts, true);
                    }
                     
                    evalResult(r.gain, prediction); 
                }
                 
            }

            var res = (double)hits / ((double)misses + hits);

            double falsesP = (falses * 100 / (probes == 0.0 ? 1.0 : probes));

            Log.info("ML", "### CUSTOM VALIDATION ################################################################################");
            Log.info("ML", "Customvalidation total datapoints considered (" + size + ") with prediction probes ("+probes+")");
            Log.info("ML", "Customvalidation ended in hits (" + hits + ") vs misses (" + misses + ") with ratio (" + res.R(2) + ")");
            Log.info("ML", "Customvalidation ignored datapoints (" + (ignored) + ") vs decisions measured (" + (misses + hits) + ")");
            Log.info("ML", "Customvalidation calced in hits (" + (hits - misses) + ")");
            Log.info("ML", "Customvalidation false labels detected (" + (falses) + ":"+(falsesP.Round(0))+"%) with false crossovers (" + crossfalses + ")");
            Log.info("ML", "Customvalidation void predictions, ending in no conclusion (" + voidpredictions + ") (included in falses)");

            return res;
        }


        private static void evalResult(double pGain, double pPrediction)
        {
            if (pPrediction == 0)
                return;

            if (pPrediction != 0 && pGain == 0)
            {
                // not a hit or miss
                // shouldn't happen, with equalDirection filter.
            }

            if (pGain.EqualsDirection(pPrediction))
                hits++;
            else
                misses++;

        }

        private static (double gain, double distance, bool crossover) getGain(long i, int pTimeout, FeatureDataSet pDS, double pPrediction, double pTickedPrice, DateTimeOffset pTS, bool pDocument = false)
        {
            double gain = 0;
            var data = pDS.datapoints;
            var min = pTickedPrice;
            var max = pTickedPrice;

            if (pDocument)
                Log.console("SITUATION@" + i + "> GAIN: " + data[i].label.gain + " LABEL: " + data[i].label + " PREDICTION: " + pPrediction + " BASELINEPRICE: " + pTickedPrice);

            for (long k = 1; k + i < pDS.Count; k++)
            {
                ref DataPoint dp = ref data[i + k];

                var duration = (dp.ts - pTS).TotalMilliseconds;
                var inBlackout = duration < pTimeout;
                var distance = dp.label.duration;

                min = Math.Min(min, dp.tickedprice);
                max = Math.Max(max, dp.tickedprice);

                gain = dp.tickedprice - pTickedPrice;

                if (pDocument)
                    Log.console("+" + k + "> DURATION: " + duration + " TICKEDPRICE: " + dp.tickedprice + " GAIN " + gain + " BLACKOUT: " + inBlackout);

                if (inBlackout)
                    continue;

                if (/*useTimeout == false && */gain == 0)
                    continue;                   

                return (gain.toUnit(), duration, gain > 0 ? min < pTickedPrice : max > pTickedPrice);
            }

            return (0, 0, false);
        }


        private static void lookAhead(long i, int pTimeout, FeatureDataSet pDS, double pPrediction, double pTickedPrice, DateTimeOffset pTS)
        {
            double gain = 0;
            var data = pDS.datapoints;

            for (long k = 1; k + i < pDS.Count; k++)
            {
                ref DataPoint dp = ref data[i + k];

                var duration = (dp.ts - pTS).TotalMilliseconds;
                var inBlackout = duration < pTimeout;
                var distance = dp.label.duration;

                /*
                if ((data[i].gain > 0 && dp.tickedprice < price) || (data[i].gain < 0 && dp.tickedprice > price)) {

                    if (inBlackout == false)
                        misses++;
                ²
                    gain = 0;

                    break;
                }*/

                if (inBlackout)
                    continue;

                gain = dp.tickedprice - pTickedPrice;

                // go on until price movement
                if (gain == 0)
                    continue;

                // wrong
                if ((pPrediction > 0 && gain < 0) || (pPrediction < 0 && gain > 0)/* || (prediction != 0 && gain == 0)*/)
                {
                    misses++;
                    return;
                }

                // right
                if ((pPrediction > 0 && gain > 0) || (pPrediction < 0 && gain < 0))
                {
                    hits++;
                    return;
                }

                throw new Exception("Should never be reached");
            }
        }

    }
}
