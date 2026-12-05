using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Linearizer
    { /*
        protected class pad
        {
            public int index;
            public EXUBuffer<EXU> exus;
            public Asset asset;

            public EXU? getCandidate(bool pLocalIndexing)
            {
                if (pLocalIndexing == false)
                    return this.exus[0];

                return this.exus.Count() > this.index ? this.exus.getRawBuffer()[this.index] : null;
            }
        }

        protected Dictionary<long, pad> buffer;
        protected EXU? current;
        protected bool localIndexTracking;
        public int Count;


        public Dictionary<Candles.RES, long> timeindicies;

        public Asset focus;

        public void focusOn(Asset pAsset)
        {
            this.focus = pAsset;
        }

        public void reset() 
        {
            this.current = null;
        }

        public Linearizer(bool pLocalIndexTracking)
        {
            this.localIndexTracking = pLocalIndexTracking;
            this.buffer = new Dictionary<long, pad>();
            this.Count = 0;
        }



        public void addSegment(Asset pAsset, EXUBuffer<EXU> pEXUS)
        {
            if (this.buffer.ContainsKey(pAsset.id) == false)
            {
                this.buffer.Add(pAsset.id, new pad()
                {
                    asset = pAsset,
                    exus = pEXUS,
                    index = 0
                });

                this.Count += pEXUS.Count();

              //  Cramos.get().mod<Counter>().Count("Linearizer::AddedTrade", pTrades.Count());
            }
        }

        /*
        public List<SimpleEXU> EXUSort(IEnumerable<SimpleEXU> pTrades)
        {
            return pTrades.OrderBy(x => x.datetime.Ticks).ThenBy(x => x.id).ToList();
        }
*//*
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual (Asset asset, EXU exu)? getTrade()
        {
            Asset asset;

            try
            {
                if (this.buffer.Count == 1) {

                    var tmp = this.buffer.Values.First().getCandidate(this.localIndexTracking);
                    
                    this.current = tmp.exu

                    if (this.localIndexTracking)
                        this.buffer.Values.First().index++;
                    /*
                    if (this.current!=null && this.current.id == 2022112100002374187)
                    {
                        var i = this.buffer.Values.First().index;
                        var sub = this.buffer.Values.First().exus.getRawBuffer().ToArray().SubArray(i - 10, 100);
                        var halt = true;
                    }*//*

                    this.current.asset = this.buffer.Values.First().asset;

                    return this.current!=null ? (this.buffer.Values.First().asset, this.current) : null;
                }

                do
                {                    
                    this.current = this.buffer.Values.Select(x=>x.getCandidate(this.localIndexTracking)).Where(x => x!=null).FirstOrDefault();
                  
                    if (this.current==null)
                        return (null, null);
                    
                    asset = this.buffer[this.current.asset].asset;

                    if (this.focus == null || this.focus.id == asset.id)
                        break;

                    if (this.localIndexTracking)
                        this.buffer[this.current.asset].index++;
                    else
                        asset.history.trades.incFollowIndex();

                } while (true);
                
                
                return this.current!=null ? (asset, this.current) : null;
            }
            catch (Exception e)
            {
                Log.error("SpoolIndexer", "Error during next calculation (" + e.Message + ")");
            }

            return (null, null);
        }      */
    }
}
