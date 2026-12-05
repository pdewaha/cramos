using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;


namespace Cramos
{
    public partial class Cacher
    {
        public static bool CACHE_ENABLED = false;
    

        public static int MISS_COUNT, HIT_COUNT, ALLOCS;
        /*
        public cacheContainer<double> scalar;
        public cacheContainer<(double, double)> doubles;
        public cacheContainer<(double, double, double)> multi;


        public Cacher()
        {
            this.scalar = new cacheContainer<double>();
            this.doubles = new cacheContainer<(double, double)>();
            this.multi = new cacheContainer<(double, double, double)>();
        }
      

        public void calculate(Asset pAsset, cacheContainer<double>.cachable pPointer, Candles.RES pResolution, double pA = 0, double pB = 0)
        {
            if (CACHE_ENABLED == false)
                return;

            this.scalar.massEval(pAsset, pPointer, pResolution, pA, pB, double.NaN);            
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ResultSet<double> call(Asset pAsset, cacheContainer<double>.cachable pPointer, double pLength, double pA = 0, double pB = 0)
        {
            var index = pAsset.features[0]._index(Candles.RES.TRADES);


            if (CACHE_ENABLED == false || index.HasValue==false || this.scalar.haveCache(pAsset, pPointer, pA, pB)==false)
                return new ResultSet<double>(pPointer(pAsset, pLength, pA, pB));
 
            return this.scalar.eval(pAsset, pPointer, index, (int) pLength, pA, pB);
        }

        public void calculate(Asset pAsset, cacheContainer<(double, double)>.cachable pPointer, Candles.RES pResolution, double pA = 0, double pB = 0)
        {
            if (CACHE_ENABLED == false)
                return;
  
            this.doubles.massEval(pAsset, pPointer, pResolution, pA, pB, (double.NaN, double.NaN));

        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ResultSet<(double, double)> call(Asset pAsset, cacheContainer<(double, double)>.cachable pPointer, double pLength, double pA = 0, double pB = 0)
        {
            var index = pAsset.features[0]._index(Candles.RES.TRADES);

            if (CACHE_ENABLED == false || index.HasValue == false || this.doubles.haveCache(pAsset, pPointer, pA, pB) == false)
                return new ResultSet<(double, double)>(pPointer(pAsset, pLength, pA, pB));

            return this.doubles.eval(pAsset, pPointer, index, (int)pLength, pA, pB);
        }

        public void calculate(Asset pAsset, cacheContainer<(double, double, double)>.cachable pPointer, Candles.RES pResolution, double pA = 0, double pB = 0)
        {
            if (CACHE_ENABLED == false)
                return;
            
             this.multi.massEval(pAsset, pPointer,  pResolution, pA, pB, (double.NaN, double.NaN, double.NaN));
           
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ResultSet<(double, double, double)> call(Asset pAsset, cacheContainer<(double, double, double)>.cachable pPointer, double pLength, double pA = 0, double pB = 0)
        {
            var index = pAsset.features[0]._index(Candles.RES.TRADES);

            if (CACHE_ENABLED == false || index.HasValue == false || this.multi.haveCache(pAsset, pPointer, pA, pB) == false)
                return new ResultSet<(double,double,double)>(pPointer(pAsset, pLength, pA, pB));

            return this.multi.eval(pAsset, pPointer, index, (int)pLength, pA, pB);
        }


        /*
      public bool hasCache()
      {
          return this.scalar != null && this.scalar.hasCache() &&
                  this.doubles != null && this.doubles.hasCache() &&
                  this.multi != null && this.multi.hasCache();
      }*//*

        public void removeDirty()
        {
            scalar.removeDirty();
            doubles.removeDirty();
            multi.removeDirty();
            //Log.info("CACHER", "For asset ("+this.features.asset.symbol+") have ("+entries+"), now cleaned up to ("+this.cache.Count()+")");
        }

        public void setDirty()
        {
            scalar.setDirty();
            doubles.setDirty();
            multi.setDirty();
        }*/
    }
}
