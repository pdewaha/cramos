using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class RawLiquidation
    {
        public Guid id;
        public long sequence;
        public long asset;

        public double price;
        public double size; // float?

        public double?[] metrics; // float?
        public double?[] computed; //float?

        public DateTimeOffset datetime;
        public long delay;
         
        public static RawLiquidation fromTardis(Cramos pCramos, TardisCSVLiquidations pL, long pSequence)
        {
            return new RawLiquidation()
            {
                id = pL.getID(),
                asset = pCramos.getAsset(pL.symbol).id,
                metrics = new double?[0],
                computed = new double?[0],
                datetime = pL.getTimestamp(),
                delay = (pL.getLocalTimestamp() - pL.getTimestamp()).Ticks,
                price = (double)pL.price,
                size = (double)(pL.side == "sell" ? -pL.amount : pL.amount),
                sequence = pSequence
                
            };
        }
    }
}
