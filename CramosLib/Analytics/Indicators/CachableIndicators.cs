using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{/*
    public partial class CachableIndicators : Indicators
    {
        

        class cacheEntry
        {
            public long asset;
            public long hash;
            public int pointer;
            public double[,] buffer;
        }

        public static bool CACHE_ENABLED = false;
        public static int MISS_COUNT, HIT_COUNT, ALLOCS;

        //private double[][] tmp = null;
        private Dictionary<long, Dictionary<long, cacheEntry>> cache;
        

        public CachableIndicators(AssetFeatures pAssetFeatures) : base(pAssetFeatures)
        {
            this.cache = new Dictionary<long, Dictionary<long, cacheEntry>>();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private cacheEntry getCachedAndAllocate(Asset pAsset, long pHash, int pIndex, int pRows, Func<AssetFeatures, double> pInput1, Func<AssetFeatures, double> pInput2 = null, Func<AssetFeatures, double> pInput3 = null, Func<AssetFeatures, double> pInput4 = null)
        {
            if (this.cache.ContainsKey(pAsset.id) == false)
                this.cache.Add(pAsset.id, new Dictionary<long, cacheEntry>());

            if (this.cache[pAsset.id].ContainsKey(pHash) == false)
            {
                // Fake call and measure which resolution
                var stack = this.features.pointer;
                pInput1(this.features[0]);
                this.features.pointer = stack;

                var res = this.features.resolution;
                var size = this.features._size(res);
                this.cache[pAsset.id].Add(pHash, new cacheEntry()
                {
                    buffer = new double[size, pRows],
                    pointer = 0,
                    hash = pHash,
                    asset = pAsset.id
                });

                ALLOCS++;

                if (ALLOCS > 1000)
                    throw new Exception("Too many cache allocations, logical inconsistency");
            }
            

            return this.cache[pAsset.id][pHash];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long calchash(indicator pIndicator, double pOption, int pSelectorHash)
        {
            return (long)((pIndicator.GetHashCode() << 32) * pOption * pSelectorHash);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double[] executeSimple(indicator pIndicator, int pPeriod, double pOption, int pLength, Func<AssetFeatures, double> pSelector)
        {
            if (CACHE_ENABLED == false)
                return base.executeSimple(pIndicator, pPeriod, pOption, pLength, pSelector, pCachable);

            var tmp = this.executeMultiWithOptions(pIndicator, pPeriod, new double[] { pOption }, pLength, 1, pSelector, null, null, null, pCachable);

            return tmp!= null ? tmp[0] : null;
        }

        public override double[][] executeMultiWithOptions(tinet.indicator pIndicator, int pPeriod, double[] pOptions, int pLength, int pExpectedOutputRows, Func<AssetFeatures, double> pInput1, Func<AssetFeatures, double> pInput2, Func<AssetFeatures, double> pInput3, Func<AssetFeatures, double> pInput4)
        {

            if (CACHE_ENABLED == false || pCachable==false)
                return base.executeMultiWithOptions(pIndicator, pPeriod, pOptions, pLength, pExpectedOutputRows, pInput1, pInput2, pInput3, pInput4, pCachable);

            var index = this.features[0]._index(Candles.RES.TRADES).Value;
            var hash = this.calchash(pIndicator, pOptions.Sum(x => x), (pInput1?.GetHashCode() ?? 0 + pInput2?.GetHashCode() ?? 0 + pInput3?.GetHashCode() ?? 0 + pInput4?.GetHashCode() ?? 0));
            var cPointer = this.getCachedAndAllocate(this.features.asset, hash, index, pExpectedOutputRows, pInput1, pInput2, pInput3, pInput4);
            var missing = (index - cPointer.pointer) + 1;
            var start_len = pIndicator.start(new double[] { pPeriod });
            var elen = pLength - start_len;
            var len = Math.Max(missing + start_len , pLength);

            if (len <= 0)// pLength)
                return null;

            if (index >= cPointer.pointer)
            {
                MISS_COUNT++;

                var tmp = base.executeMultiWithOptions(pIndicator, pPeriod, pOptions, len, pExpectedOutputRows, pInput1, pInput2, pInput3, pInput4, pCachable);

                for (int k = 0; k < pExpectedOutputRows; k++)
                    for (int i = 0,j=len-start_len-missing; i < missing; i++, cPointer.pointer++, j++)                    
                        cPointer.buffer[cPointer.pointer, k] = tmp == null ? double.NaN : tmp[k][j];
  
                    
                    //this.cPointer.Add(new double[] { this.result[0][j] }/*, this.result[1][j], this.result[2][j], this.result[3][j] });

                        // Log.console("INDEX: " + index + ", added with size now (" + this.cPointer.Count() + ") and tradebuffer size (" + this.features.asset.history.datapoints.Count() + ")");
            } else
                HIT_COUNT++;

            var output = new double[pExpectedOutputRows][];

            for (int k = 0; k < pExpectedOutputRows; k++)
            {
                output[k] = new double[elen];
                for (int i = 0, j = cPointer.pointer - elen; i < elen; i++, j++)
                    output[k][i] = (j < 0) ? Double.NaN : cPointer.buffer[j,k];
            }    

            return output;
        }

     
        /*
         *  public override double[] executeSimple(indicator pIndicator, int pPeriod, double pOption, int pLength, Func<AssetFeatures, double> pSelector)
        {
            if (CACHE_ENABLED == false)
                return base.executeSimple(pIndicator, pPeriod, pOption, pLength, pSelector);

            var index = this.features[0]._index(Candles.RES.TRADES);
            var hash = this.hash(pIndicator, pOption, pSelector.GetHashCode());
            var cached = this.getCachedAndAllocate(this.features.asset, hash, index);
            var cbuffer = this.cache[this.features.asset.id][hash];
            var missing = (index - cbuffer.Count())+1;

            if (cached == null)
            {
                
                var len =  Math.Max(missing+pPeriod-1, pLength);
                if (len <= 0)// pLength)
                    return null;

                resetStructures();

                tmp = base.executeSimple(pIndicator, pPeriod, pOption, len, pSelector);
                if (tmp == null || tmp.Count() == 0)
                    return null;

                
                for (int i = 0, j = output_length-missing; i < missing; i++, j++)
                    cbuffer.Add(new double?[] { tmp[j] });

               // Log.console("INDEX: " + index + ", added with size now (" + cbuffer.Count() + ") and tradebuffer size (" + this.features.asset.history.datapoints.Count() + ")");
            }


            var output = new double[output_length];
            for (int i = 0, j=cbuffer.Count()-output_length; i < output_length; i++, j++)
                 output[i] = (j < 0) ? Double.NaN :  cbuffer[j][0].Value;    

            return output;
        }

    }*/
}
