using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Terminal.Gui;

namespace Cramos
{
    public class MicroPrice : MicroMetric
    {
  
        public const ID TAG = ID.MICROPRICE;
        public override EXU.TYPE feeds => EXU.TYPE.MOB | EXU.TYPE.MBP1;
        public override double DEFAULT => double.NaN;
        
        public MicroPrice() : base(TAG) { }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override double? receiveFeed(Asset pAsset, Instrument pI, EXU pX)
        {
            if (pI.orderbook.topChanged && pI.orderbook.isValid)
            {

                var fview = pI.orderbook.GetView(1);

                
                var askAmount = fview.Asks[0].Volume;
                var askPrice = fview.Asks[0].Price;
                var bidAmount = fview.Bids[0].Volume;
                var bidPrice = fview.Bids[0].Price;
                
                double totalSize = bidAmount + askAmount;

                if (totalSize <= 0) 
                    return this.push(pX.id, pX.clientTS, (bidPrice + askPrice) / 2.0d);

                var microprice = (bidPrice * askAmount + askPrice * bidAmount) / totalSize;

                return this.push(pX.id, pX.clientTS, microprice);
            }

            return null;
        }
    }
}
