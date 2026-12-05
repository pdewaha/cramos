using Cramos.Commands;
using Microsoft.ML.Trainers.FastTree;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public class ForwardLabeling : ForwardFunction
    {
        /***
         *
         * Specialized class of a labeling engine which supports supervised learning or performance evaluation
         * 
         * Forward Labeling is per Asset, but can take datasets with multiple assets
         * 
         * Lookout Evaluator: Functions which indicates to continue evaluating future datapoints or stop lookout.
         * Extractor: Maps features to a single double value which extracts the essence of the row (~target)
         * Normalizer (optional): Take a featureset to extract final labe itself (by using other Labeled data: crossovers, gain).
         *
         **/

        private Func<DataPoint, DateTimeOffset> forwardDistance;
        private dpEvaluator extractorCB, normalizerCB;
        private lookoutEvaluator lookout;
        
        public delegate bool lookoutEvaluator(double volume, double count, long ms, double gain);
        public delegate float dpEvaluator(ref DataPoint pDP);
        
        public ForwardLabeling(IFeatureModel pModel, lookoutEvaluator pMS, dpEvaluator pExtractor, dpEvaluator pNormalizer, Action pInit=null) : base (pModel, null, pInit)
        {
            this.setEvaluator = this.scan;
            this.extractorCB = pExtractor;
            this.normalizerCB = pNormalizer;
            this.lookout = pMS;
            
        }
        
        private static long index;

        private float scan(Asset pAsset, ref DataPoint pCurrent, ScalableStructureRunner pRunner)
        {

            pCurrent.label.drawdown = 0;
            pCurrent.label.drawup = 0;
            pCurrent.label.crossovers = 0;
            //  currentTmp.potential = 0;

            // No good logic, extractor should return simple calculation, e.g. price, use first price vs last price to gain
            
            double baseMeasure = this.extractorCB(ref pCurrent);
            double volume = 0d;
            int distance = 0;
            var inRange = false;

            if (index++ == 10)
            {
                var halt = true;
            }

            foreach (ref var dp in pRunner)
            {
                if (dp.asset != pAsset.id)
                    continue;


                this.interpret(pAsset, ref pCurrent,ref dp, baseMeasure, this.extractorCB(ref dp));

                distance++;
                volume += dp.tickedprice * dp.tickedvolume;

                if (this.lookout(volume, distance, (long)(dp.ts - pCurrent.ts).TotalMilliseconds, pCurrent.label.gain))
                {
                    pCurrent.label.duration = (float) (dp.ts - pCurrent.ts).TotalMilliseconds;

                    return (this.normalizerCB != null) ? this.normalizerCB(ref pCurrent) : pCurrent.label.gain;
                }                
            }
          
            pCurrent.label.gain = float.NaN;

            return 0;
        }
        
 

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void interpret(Asset pAsset, ref DataPoint current, ref DataPoint forward, double baseMeasure, double currMeasure)
        {

            var gain = currMeasure - baseMeasure;

            current.label.drawdown = (float)Math.Min(current.label.drawdown, gain);
            current.label.drawup = (float)Math.Max(current.label.drawup, gain);
            
            if ((current.label.gain > 0 && gain < 0) || (current.label.gain < 0 && gain > 0))
                current.label.crossovers++;

            //approx
            if (current.label.crossovers ==0 && (current.label.drawup !=0 && current.label.drawdown !=0))
                current.label.crossovers++;

            current.label.gain = (float) gain;
            current.label.duration = (float) (forward.ts - current.ts).TotalMilliseconds;
        }
    }
}
