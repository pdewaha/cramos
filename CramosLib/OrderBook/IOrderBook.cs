using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public struct PriceLevel
    {
        public double Price;
        public long Volume;
        public uint Count; // Number of orders at this level
    }

    /// <summary>
    /// A stack-allocated or reusable view of the book to avoid heap allocations.
    /// </summary>
    public struct FastBookView
    {
        public ArraySegment<PriceLevel> Bids;
        public ArraySegment<PriceLevel> Asks;
    }

    public interface IOrderBook
    {
        void Absorb(EXU msg);
        void Print(int depth = 5);
        long GetChecksum();
        [JsonIgnore]
        bool isValid { get; }
        [JsonIgnore]
        bool topChanged { get; }

        public long getVolume();
        // Zero-allocation access to aggregated state
        FastBookView GetView(int depth);
    }
}
