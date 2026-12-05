using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Framework.OrderBook
{
    internal class InstrumentGroup
    {
        public const bool FOOLPROOF = true;

        public uint InstrumentId { get; }
        public struct pad
        {
            public IOrderBook obCheck;
            public IOrderBook orderbook;
            public ulong publisher;
            public ulong instrument;
        }

        private readonly Dictionary<ushort,pad> _publisherBooks = new();

        public InstrumentGroup(uint id) => InstrumentId = id;

        public void Apply(EXU msg)
        {
            if (!_publisherBooks.TryGetValue(msg.publisherid, out var pad))
            {
                _publisherBooks[msg.publisherid] = new pad() { orderbook = (IOrderBook)new FastLimitOrderBook(), instrument = msg.instrument, publisher = msg.publisherid, obCheck = FOOLPROOF ? new FoolProofOrderBook() : null };
            }
            else
            {
                _publisherBooks[msg.publisherid].orderbook.Absorb(msg);

                if (_publisherBooks[msg.publisherid].obCheck != null)
                    _publisherBooks[msg.publisherid].obCheck.Absorb(msg);
            }
        }

        public void Print(int depth)
        {
            foreach (var pub in _publisherBooks)
            {
                Log.console($"\n>>> Reference Fast OB [Instrument: {InstrumentId}] [Publisher: {pub.Key}]");
                pub.Value.orderbook.Print(depth);

                if (pub.Value.obCheck != null)
                {
                    Log.console($"\n>>> Foolproof OB [Instrument: {InstrumentId}] [Publisher: {pub.Key}]");
                    pub.Value.obCheck.Print(depth);
                }

                Log.console("####################################################################################");
            }
        }
    }

    public class MarketManager
    {
        private readonly Dictionary<uint, InstrumentGroup> _instruments = new();

        public void Absorb(EXU msg)
        {
            if (!_instruments.TryGetValue(msg.instrument, out var instrument))
            {
                instrument = new InstrumentGroup(msg.instrument);
                _instruments[msg.instrument] = instrument;
            }

            instrument.Apply(msg);
        }

        public void PrintAll(int depth = 5)
        {
            Log.console($"\n=== Market Snapshot ({_instruments.Count} Instruments) ===");
            foreach (var inst in _instruments.Values)
            {
                inst.Print(depth);
            }
        }
    }
}
