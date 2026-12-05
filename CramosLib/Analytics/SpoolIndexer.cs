using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class _SpoolIndexer : Linearizer
    {
        public _SpoolIndexer(List<Asset> pAssets, bool pLocalIndexFollower = false) : base(pLocalIndexFollower)
        {

        /*    foreach (var asset in pAssets)
            {
                asset.history.reset(0);
                base.addSegment(asset, asset.history.trades.Cast<EXU>().ToList());
            }*/
        }

        public _SpoolIndexer(Asset pAsset, bool pLocalIndexFollower = false) : base(pLocalIndexFollower)
        {/*
            pAsset.history.reset(0);
            base.addSegment(pAsset, pAsset.history.trades.Cast<EXU>().ToList());*/
        }

        public bool findStart(DateTimeOffset pStart, int pMinCushion=0)
        {/*

            for (var i = 0; i < this.buffer.Count; i++)
            {
                var pad = this.buffer.Values.ElementAt(i);
                var incr = 0;

                pad.asset.history.reset(0);

                if (pad.exus.Count() > 0) { 

                    while (pad.exus[0] != null && (pad.exus[0].datetime < pStart || pad.exus.getCushion() < pMinCushion))
                    {
                        pad.asset.history.trades.incFollowIndex();
                        incr++;
                    }

                    if (pad.exus[0] == null)
                    {
                        Log.error("SPOOLINDEXER", "Couldn't find start in grinder");
                        return false;
                    }
                }            
                /*
                 * 
                minimiation risque
                confiance avec 
                estimation en ligne avec notre avis
                 *//*
                Log.debug("SPOOLINDEXER", "For (" + pad.asset.symbol + ") had increment (" + incr + ") times");
            }
            */
    
            return true;
        }

    }
}
