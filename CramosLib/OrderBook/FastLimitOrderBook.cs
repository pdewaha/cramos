using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Cramos
{
   
    public class FastLimitOrderBook : IOrderBook
    {
        private readonly Dictionary<ulong, (EXU.SIDE Side, double Price)> _ordersById = new(10000);
        private readonly Dictionary<double, long> _bidVolumes = new(2000);
        private readonly Dictionary<double, long> _askVolumes = new(2000);

        private readonly SortedDictionary<double, LinkedList<EXU>> _bids = new(Comparer<double>.Create((a, b) => b.CompareTo(a)));
        private readonly SortedDictionary<double, LinkedList<EXU>> _offers = new();

        private readonly PriceLevel[] _bidBuffer = new PriceLevel[100];
        private readonly PriceLevel[] _askBuffer = new PriceLevel[100];

        private bool _topChanged;
        [JsonIgnore]
        public bool topChanged => _topChanged;

        [JsonIgnore]
        public bool isValid => this._isValid && _bids.Count > 50 && _offers.Count > 50;
        private bool _isValid = false;

        [JsonIgnore]
        public int OrderCount => _ordersById.Count;

        public void Absorb(EXU msg)
        {
            // Ignore messages with no side (e.g. some summary or heartbeat messages)
            if (msg.side == EXU.SIDE.None && msg.action != EXU.Action.Clear)
                return;

            // Capture top of book state for change detection
            double oldBidPx = _bids.Count > 0 ? _bids.Keys.First() : -1.0;
            long oldBidVol = oldBidPx != -1.0 ? _bidVolumes[oldBidPx] : 0;
            double oldAskPx = _offers.Count > 0 ? _offers.Keys.First() : -1.0;
            long oldAskVol = oldAskPx != -1.0 ? _askVolumes[oldAskPx] : 0;

            switch (msg.action)
            {
                case EXU.Action.Add: HandleAdd(msg); break;
                case EXU.Action.Cancel: HandleCancel(msg); break;
                case EXU.Action.Modify: HandleModify(msg); break;
                case EXU.Action.Clear: Clear(); break;
            }

            double newBidPx = _bids.Count > 0 ? _bids.Keys.First() : -1.0;
            long newBidVol = newBidPx != -1.0 ? _bidVolumes[newBidPx] : 0;
            double newAskPx = _offers.Count > 0 ? _offers.Keys.First() : -1.0;
            long newAskVol = newAskPx != -1.0 ? _askVolumes[newAskPx] : 0;

            _topChanged = (Math.Abs(oldBidPx - newBidPx) > double.Epsilon || oldBidVol != newBidVol ||
                          Math.Abs(oldAskPx - newAskPx) > double.Epsilon || oldAskVol != newAskVol);

            if (msg.IsSnapshot() && msg.IsLast())
                this._isValid = true;
        }

        private void HandleAdd(EXU msg)
        {
            if (msg.IsTob())
            {
                ClearSide(msg.side);
                // Note: price check for double sentinel (Infinity or 0)
                if (double.IsNaN(msg.price) || msg.price == 0) return;
            }

            if (_ordersById.ContainsKey(msg.orderid)) RemoveOrderInternal(msg.orderid);

            _ordersById.Add(msg.orderid, (msg.side, msg.price));

            var levels = msg.side == EXU.SIDE.Bid ? _bids : _offers;
            var vols = msg.side == EXU.SIDE.Bid ? _bidVolumes : _askVolumes;

            if (!levels.TryGetValue(msg.price, out var list))
            {
                list = new LinkedList<EXU>();
                levels.Add(msg.price, list);
                vols[msg.price] = 0;
            }

            list.AddLast(msg);
            vols[msg.price] += msg.size;
        }

        private void HandleCancel(EXU msg)
        {
            if (!_ordersById.TryGetValue(msg.orderid, out var info)) return;

            var levels = info.Side == EXU.SIDE.Bid ? _bids : _offers;
            var vols = info.Side == EXU.SIDE.Bid ? _bidVolumes : _askVolumes;

            if (levels.TryGetValue(info.Price, out var list))
            {
                var node = FindOrderNode(list, msg.orderid);
                if (node != null)
                {
                    uint actualRemoved = Math.Min(msg.size, node.Value.size);
                    vols[info.Price] -= actualRemoved;

                    if (msg.size >= node.Value.size)
                    {
                        list.Remove(node);
                        _ordersById.Remove(msg.orderid);
                        if (list.Count == 0)
                        {
                            levels.Remove(info.Price);
                            vols.Remove(info.Price);
                        }
                    }
                    else
                    {
                        var updated = node.Value;
                        updated.size -= msg.size;
                        node.Value = updated;
                    }
                }
            }
        }

        private void HandleModify(EXU msg)
        {
            if (!_ordersById.TryGetValue(msg.orderid, out var info))
            {
                HandleAdd(msg);
                return;
            }

            if (Math.Abs(info.Price - msg.price) > double.Epsilon || info.Side != msg.side)
            {
                RemoveOrderInternal(msg.orderid);
                HandleAdd(msg);
            }
            else
            {
                var levels = info.Side == EXU.SIDE.Bid ? _bids : _offers;
                var vols = info.Side == EXU.SIDE.Bid ? _bidVolumes : _askVolumes;

                var node = FindOrderNode(levels[info.Price], msg.orderid);
                if (node != null)
                {
                    long diff = (long)msg.size - node.Value.size;
                    vols[info.Price] += diff;

                    var updated = node.Value;
                    updated.size = msg.size;
                    node.Value = updated;
                }
            }
        }

        private void RemoveOrderInternal(ulong id)
        {
            if (_ordersById.Remove(id, out var info))
            {
                var levels = info.Side == EXU.SIDE.Bid ? _bids : _offers;
                var vols = info.Side == EXU.SIDE.Bid ? _bidVolumes : _askVolumes;

                if (levels.TryGetValue(info.Price, out var list))
                {
                    var node = FindOrderNode(list, id);
                    if (node != null)
                    {
                        vols[info.Price] -= node.Value.size;
                        list.Remove(node);
                    }
                    if (list.Count == 0)
                    {
                        levels.Remove(info.Price);
                        vols.Remove(info.Price);
                    }
                }
            }
        }

        private void ClearSide(EXU.SIDE side)
        {
            if (side == EXU.SIDE.Bid) { _bids.Clear(); _bidVolumes.Clear(); }
            else { _offers.Clear(); _askVolumes.Clear(); }

            var idsToRemove = _ordersById.Where(x => x.Value.Side == side).Select(x => x.Key).ToList();
            foreach (var id in idsToRemove) _ordersById.Remove(id);
        }

        private void Clear()
        {
            _ordersById.Clear();
            _bids.Clear();
            _offers.Clear();
            _bidVolumes.Clear();
            _askVolumes.Clear();

            this._isValid = false;
        }

        private LinkedListNode<EXU> FindOrderNode(LinkedList<EXU> list, ulong id)
        {
            for (var node = list.First; node != null; node = node.Next)
                if (node.Value.orderid == id) return node;
            return null;
        }

        public long GetChecksum()
        {
            long checksum = 0;
            foreach (var list in _bids.Values.Concat(_offers.Values))
                foreach (var o in list)
                {
                    checksum ^= (long)o.orderid;
                    checksum ^= BitConverter.DoubleToInt64Bits(o.price);
                    checksum ^= (long)o.size;
                }
            return checksum;
        }

        public FastBookView GetView(int depth)
        {
            depth = Math.Min(depth, 100);
            int bCount = 0;
            foreach (var kvp in _bids)
            {
                if (bCount >= depth) break;
                _bidBuffer[bCount++] = new PriceLevel { Price = kvp.Key, Volume = _bidVolumes[kvp.Key] };
            }
            int aCount = 0;
            foreach (var kvp in _offers)
            {
                if (aCount >= depth) break;
                _askBuffer[aCount++] = new PriceLevel { Price = kvp.Key, Volume = _askVolumes[kvp.Key] };
            }
            return new FastBookView { Bids = new ArraySegment<PriceLevel>(_bidBuffer, 0, bCount), Asks = new ArraySegment<PriceLevel>(_askBuffer, 0, aCount) };
        }

        public void Print(int depth = 5)
        {
            var view = GetView(depth);

            Log.console($"\n--- FAST MBO BOOK (Orders: {OrderCount} | Checksum: {GetChecksum()}) ---");
            Log.console($"TopChanged: {topChanged} | Pressure: {MarketMetrics.GetLinearPressure(view):F4}");

            for (int i = view.Asks.Count - 1; i >= 0; i--)
            {
                var lvl = view.Asks.Array[view.Asks.Offset + i];
                Log.console($"ASK | {lvl.Price,10:F5} | Vol: {lvl.Volume,6}");
            }

            if (view.Asks.Count > 0 && view.Bids.Count > 0)
            {
                double spread = view.Asks.Array[view.Asks.Offset].Price - view.Bids.Array[view.Bids.Offset].Price;
                Log.console(spread < 0 ? $"!!! INVERTED: {spread:F5}" : $"--- SPREAD: {spread:F5} ---");
            }

            for (int i = 0; i < view.Bids.Count; i++)
            {
                var lvl = view.Bids.Array[view.Bids.Offset + i];
                Log.console($"BID | {lvl.Price,10:F5} | Vol: {lvl.Volume,6}");
            }
        }

        public long getVolume() => this._askVolumes.Values.Sum() + this._bidVolumes.Values.Sum();
    }
}