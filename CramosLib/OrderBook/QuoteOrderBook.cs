using System;
using System.Collections.Generic;
using System.Linq;

namespace Cramos
{
    /// <summary>
    /// Ultra-optimized Order Book for MBP1 data using primitive fields.
    /// Zero-allocation updates and O(1) complexity.
    /// </summary>
    public class QuoteOrderBook : IOrderBook
    {
        // Primitive storage for Top-of-Book
        private double _bestBidPrice = -1.0;
        private long _bestBidSize = 0;
        private uint _bestBidCount = 0;

        private double _bestAskPrice = -1.0;
        private long _bestAskSize = 0;
        private uint _bestAskCount = 0;

        // Reusable buffers for View generation
        private readonly PriceLevel[] _bidBuffer = new PriceLevel[1];
        private readonly PriceLevel[] _askBuffer = new PriceLevel[1];

        private bool _topChanged;
        public bool topChanged => _topChanged;
        public bool isValid => _isInitialized && _bestBidSize > 0 && _bestAskSize > 0;
        private bool _isInitialized = false;

        public void Absorb(EXU msg)
        {
            // Capture state for change detection
            double oldBidPx = _bestBidPrice;
            long oldBidVol = _bestBidSize;
            uint oldBidCount = _bestBidCount;
            double oldAskPx = _bestAskPrice;
            long oldAskVol = _bestAskSize;
            uint oldAskCount = _bestAskCount;

            if (msg.type == EXU.TYPE.MBP1)
            {
                HandleMbpUpdate(msg);
            }
            else if (msg.action == EXU.Action.Clear)
            {
                Clear();
            }

            // High-speed top change check using primitives (including counts)
            _topChanged = (Math.Abs(oldBidPx - _bestBidPrice) > double.Epsilon ||
                          oldBidVol != _bestBidSize ||
                          oldBidCount != _bestBidCount ||
                          Math.Abs(oldAskPx - _bestAskPrice) > double.Epsilon ||
                          oldAskVol != _bestAskSize ||
                          oldAskCount != _bestAskCount);

            if (msg.IsSnapshot() && msg.IsLast())
            {
                Log.console("Setting ordebrook to true");
                this._isInitialized = true;
            }
        }

        private void HandleMbpUpdate(EXU msg)
        {
            // Direct primitive assignment - the fastest possible update path
            _bestBidPrice = msg.bidPrice;
            _bestBidSize = (long)msg.bidSize;
            _bestBidCount = msg.bidCount;

            _bestAskPrice = msg.askPrice;
            _bestAskSize = (long)msg.askSize;
            _bestAskCount = msg.askCount;

            // Sanity check for zero/negative values (common in empty books)
            if (_bestBidPrice <= 0 || _bestBidSize <= 0)
            {
                _bestBidPrice = -1.0;
                _bestBidSize = 0;
                _bestBidCount = 0;
            }
            if (_bestAskPrice <= 0 || _bestAskSize <= 0)
            {
                _bestAskPrice = -1.0;
                _bestAskSize = 0;
                _bestAskCount = 0;
            }
        }

        public void Clear()
        {
            _bestBidPrice = -1.0;
            _bestBidSize = 0;
            _bestBidCount = 0;
            _bestAskPrice = -1.0;
            _bestAskSize = 0;
            _bestAskCount = 0;
            _isInitialized = false;
            Log.console("Resetting ordebrook to false");
        }

        public FastBookView GetView(int depth = 1)
        {
            int bCount = 0;
            if (_bestBidSize > 0)
            {
                _bidBuffer[0] = new PriceLevel { Price = _bestBidPrice, Volume = _bestBidSize, Count = _bestBidCount };
                bCount = 1;
            }

            int aCount = 0;
            if (_bestAskSize > 0)
            {
                _askBuffer[0] = new PriceLevel { Price = _bestAskPrice, Volume = _bestAskSize, Count = _bestAskCount };
                aCount = 1;
            }

            return new FastBookView
            {
                Bids = new ArraySegment<PriceLevel>(_bidBuffer, 0, bCount),
                Asks = new ArraySegment<PriceLevel>(_askBuffer, 0, aCount)
            };
        }

        public long GetChecksum()
        {
            // Commutative XOR checksum using primitive bits, now including counts
            return BitConverter.DoubleToInt64Bits(_bestBidPrice) ^
                   _bestBidSize ^
                   (long)_bestBidCount ^
                   BitConverter.DoubleToInt64Bits(_bestAskPrice) ^
                   _bestAskSize ^
                   (long)_bestAskCount;
        }

        public void Print(int depth = 1)
        {
            Log.console($"--- MBP1 PRIMITIVE BOOK (Checksum: {GetChecksum()}) ---");

            if (_bestAskSize > 0)
                Log.console($"ASK | {_bestAskPrice,10:F5} | Vol: {_bestAskSize,6} | Cnt: {_bestAskCount}");

            if (_bestAskSize > 0 && _bestBidSize > 0)
            {
                double spread = _bestAskPrice - _bestBidPrice;
                Log.console($"--- SPREAD: {spread:F5} ---");
            }

            if (_bestBidSize > 0)
                Log.console($"BID | {_bestBidPrice,10:F5} | Vol: {_bestBidSize,6} | Cnt: {_bestBidCount}");
        }

        public long getVolume() => _bestBidSize + _bestAskSize;
    }
}