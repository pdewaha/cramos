using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public class FoolProofOrderBook : IOrderBook
    {
        // Internal state: Just a flat dictionary of OrderId -> Message
        private readonly Dictionary<ulong, EXU> _orders = new();

        [JsonIgnore]
        bool IOrderBook.topChanged { get => throw new NotImplementedException(); }

        public bool isValid => true;

        public void Absorb(EXU msg)
        {
            // 1. Global Clear (Action 'R')
            if (msg.action == EXU.Action.Clear)
            {
                _orders.Clear();
                return;
            }

            // 2. Side Reset (is_tob flag 0x40)
            // If the Top-of-Book flag is set, clear all resting orders on that side.
            if (msg.IsTob())
            {
                var toRemove = _orders.Keys.Where(id => _orders[id].side == msg.side).ToList();
                foreach (var id in toRemove) _orders.Remove(id);

                // If price is the MaxInt sentinel, it's a side-wipe only
                if (msg.price == 9223372036854775807 || msg.price == 0) return;
            }

            // 3. Process Book Actions
            switch (msg.action)
            {
                case EXU.Action.Add:
                    // Treat Add as an upsert to prevent ghost orders
                    _orders[msg.orderid] = msg;
                    break;

                case EXU.Action.Cancel:
                    if (_orders.TryGetValue(msg.orderid, out var cOrder))
                    {
                        // msg.size is the delta volume being removed
                        if (msg.size >= cOrder.size) _orders.Remove(msg.orderid);
                        else cOrder.size -= msg.size;
                    }
                    break;

                case EXU.Action.Modify:
                    // In MBO, Modify replaces the order state (price/size/side)
                    _orders[msg.orderid] = msg;
                    break;

                // Trade/Fill/None are execution reports and do not change resting depth
                default: break;
            }
        }

        /// <summary>
        /// Aggregates and prints the book from the raw order pool.
        /// </summary>
        public void Print(int depth = 5)
        {
            var allOrders = _orders.Values.ToList();

            // Aggregation: Sellers (Asks)
            var asks = allOrders.Where(o => o.side == EXU.SIDE.Ask)
                .GroupBy(o => o.price)
                .Select(g => new { Px = g.Key, Vol = g.Sum(x => (long)x.size) })
                .OrderBy(x => x.Px).Take(depth).Reverse().ToList();

            // Aggregation: Buyers (Bids)
            var bids = allOrders.Where(o => o.side == EXU.SIDE.Bid)
                .GroupBy(o => o.price)
                .Select(g => new { Px = g.Key, Vol = g.Sum(x => (long)x.size) })
                .OrderByDescending(x => x.Px).Take(depth).ToList();

            Log.console($"\n--- MBO REFERENCE BOOK (Orders: {_orders.Count} | {GetChecksum()}) ---");

            foreach (var a in asks)
                Log.console($"ASK | {a.Px * 1e-9,10:F5} | Vol: {a.Vol}");

            if (asks.Count > 0 && bids.Count > 0)
            {
                double spread = (asks.Last().Px - bids.First().Px) * 1e-9;
                Log.console(spread < 0 ? $"!!! INVERTED: {spread:F5}" : $"--- SPREAD: {spread:F5} ---");
            }

            foreach (var b in bids)
                Log.console($"BID | {b.Px * 1e-9,10:F5} | Vol: {b.Vol}");

        }

        public long GetChecksum()
        {
            long checksum = 0;
            foreach (var order in _orders.Values)
            {
                checksum ^= (long)order.orderid;
                checksum ^= (long) order.price;
                checksum ^= (long)order.size;
            }
            return checksum;
        }

        public void IOrderBook(decimal priceprecision)
        {
            throw new NotImplementedException();
        }

        public FastBookView GetView(int depth)
        {
            throw new NotImplementedException();
        }
  
        public bool topChanged() => false;

        public long getVolume() => this._orders.Sum(x => x.Value.size);


    }
}
