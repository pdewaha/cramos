using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    /// <summary>
    /// Standalone simulator that tracks "Shadow Orders" against market data.
    /// </summary>
    public class OrderBookSimulator : IBookListener
    {

        private readonly List<ShadowOrder> _myOrders = new();
        public event Action<ShadowOrder> OnOrderFilled;

        public void SubmitOrder(ulong id, long price, uint size, EXU.SIDE side, long currentLevelVolume)
        {
            _myOrders.Add(new ShadowOrder
            {
                Id = id,
                Price = price,
                Size = size,
                Side = side,
                PriorVolume = currentLevelVolume, // Everyone currently there is ahead of us
                IsFilled = false
            });
        }

        public void OnTrade(long price, uint size, EXU.SIDE side)
        {
            // Note: In MBO, a Trade/Fill message 'side' usually indicates the Aggressor.
            // We check orders on the opposite side.
            var targetSide = side == EXU.SIDE.Bid ? EXU.SIDE.Ask : EXU.SIDE.Bid;

            for (int i = _myOrders.Count - 1; i >= 0; i--)
            {
                var order = _myOrders[i];
                if (order.IsFilled || order.Side != targetSide) continue;

                // 1. Price Improvement (Trade happened at or through our price)
                bool canFill = (order.Side == EXU.SIDE.Bid && price <= order.Price) ||
                               (order.Side == EXU.SIDE.Ask && price >= order.Price);

                if (canFill)
                {
                    if (price != order.Price)
                    {
                        Fill(order);
                    }
                    else
                    {
                        // 2. Queue Position Logic (Trade happened AT our price)
                        order.PriorVolume -= size;
                        if (order.PriorVolume < 0) Fill(order);
                    }
                }
            }
        }

        public void OnBookUpdate(EXU msg)
        {
            // If the market cancels or modifies an order at our price, our queue position improves.
            if (msg.action == EXU.Action.Cancel || msg.action == EXU.Action.Modify)
            {
                foreach (var order in _myOrders)
                {
                    if (!order.IsFilled && order.Side == msg.side && order.Price == msg.price)
                    {
                        // Conservative: we assume the cancel happened ahead of us.
                        order.PriorVolume -= msg.size;
                        if (order.PriorVolume < 0) order.PriorVolume = 0;
                    }
                }
            }
        }

        private void Fill(ShadowOrder order)
        {
            order.IsFilled = true;
            OnOrderFilled?.Invoke(order);
        }

        public class ShadowOrder
        {
            public ulong Id;
            public long Price;
            public uint Size;
            public EXU.SIDE Side;
            public long PriorVolume;
            public bool IsFilled;
        }
    }

}
