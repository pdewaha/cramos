using CommandLine;
using Cramos.Framework.History;
using Microsoft.ML.Trainers.FastTree;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class InstrumentManager
    {
        [JsonIgnore]
        public Asset asset;
        public Dictionary<long, Instrument> hashmap;

        [JsonIgnore]
        public DateTimeOffset? maximum => this.last?.serverDateTime;
        public EXU last;
        public long? _activeInstrument = null;
        public long? activeInstrumentChange;
        public long? lastDayChange;

        [JsonIgnore]
        public Instrument cached;

        public Stitched stitched;

        [JsonIgnore]
        public bool inWarmUp => (last == null || this.activeInstrumentChange.HasValue == false) || (this.last.serverTS - this.activeInstrumentChange) < Settings.NanosPer4Hour;

        [JsonIgnore]
        public Instrument ActiveInstrument => this._activeInstrument == null ? null : this.hashmap[this._activeInstrument.Value];
        
        public InstrumentManager(Asset pAsset) 
        {
            this.asset = pAsset;
            this.hashmap = new();
            this.stitched = new Stitched();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Instrument getInstrument(long pID) 
        {
            if (this.cached != null && pID == this.cached.id)
                return this.cached;

            bool isNewInstrument = !this.hashmap.ContainsKey(pID);
            
            if (isNewInstrument)
            {
                Log.info("Instruments", $"Allocating new instrument id ({pID}) for asset ({this.asset.getFQSymbol()})");
                var newInstrument = new Instrument(pID);
                this.hashmap.Add(pID, newInstrument);
                
                // Notify Feed of the new instrument discovery for this asset
             
            }

            this.cached = this.hashmap[pID];
            return this.cached;
        }

        public Dictionary<long, Instrument> getInstrumentHistories() => this.hashmap;
        
        public void Clear()
        {
            this.cached = null;
            foreach (var item in this.hashmap.Values)
                item.Reset();
        }

        public void wakeup(Asset pA)
        {
            this.asset = pA;
            foreach (var i in this.hashmap.Values)
                i.wakeup();
        }

        private void choseActiveInstrument(long? pHint)
        {
            Log.console($"<{this.last.serverDateTime.R(false)}>> Chose Active Instrument: ACT[{this._activeInstrument}] Stack: " + 
                string.Join(", ", this.hashmap.Values
                    .Where(x => x.blocked == false)
                    .OrderByDescending(x => x.daily.Head.Trades)
                    .Select(x => $"{x.id} => TRADES[{x.daily.get(1).Trades}] EXP [{x.expiration.R(false)}]")));

            var hint = pHint.HasValue && this.hashmap.ContainsKey(pHint.Value) ? pHint.Value : (long?)null;
            var currentExpiration = (this._activeInstrument.HasValue) ? (DateTimeOffset?)this.ActiveInstrument.expiration : null;

            long? chosen = hint ?? this.hashmap.Values
                .Where(x => x.blocked == false && (currentExpiration.HasValue == false || x.expiration >= currentExpiration))
                .OrderByDescending(x => x.daily.get(1).Trades)
                .Select(x => x.id)
                .FirstOrDefault();

            if (chosen.HasValue == false || chosen.Value == this._activeInstrument)
                return;

            // Notify Feed of the old instrument being deactivated (if it exists)
            if (this._activeInstrument.HasValue && this.hashmap.ContainsKey(this._activeInstrument.Value))
            {
                var oldInstrument = this.hashmap[this._activeInstrument.Value];
               
            }

            this.activeInstrumentChange = this.last?.serverTS;
            this._activeInstrument = chosen.Value;

            // Notify Feed of the new instrument being activated
            var newActive = this.ActiveInstrument;
    
            Log.info("HISTORY_MNG", $"At [{activeInstrumentChange.Value.FromNanos()}] Choose instrument ({this._activeInstrument}) to be the active one ({newActive.symbol}) with expiration ({newActive.expiration.R()})");            
        }

        public void dumpMetrics()
        {
            foreach (var item in this.hashmap.Values)
                item.metrics.dump();
        }

        public bool ingestUpdate(EXU pEXU, bool pUpdateCandles)
        {
            if (pEXU.type == EXU.TYPE.STATISTICS)
            {
                var halt = true;

                
            }

            var instrument = this.getInstrument(pEXU.instrument);

            if (instrument != null)
                instrument.ingestUpdate(this.asset, pEXU, pUpdateCandles);

            if ((pEXU.isTrade || pEXU.isMBP1 || pEXU.isMOB) && pEXU.serverTS > this.last.serverTS && Utils.differentSlot(this.last.serverTS, pEXU.serverTS, 86400))
            {
                Log.console($"Invoking day change because of exu ({this.last.serverTS.FromNanos()}) vs now ({pEXU.serverTS.FromNanos()})");
                this.handleDayChange(pEXU.serverTS);   
            }

            if (pEXU.id != 0 && pEXU.IsBadTsRecv() == false)
                this.last = pEXU;

            return true;
        }

        public void handleDayChange(long pTimestamp)
        {
            long midnightTs = Utils.FloorToMidnightUtc(pTimestamp);

            if (lastDayChange.HasValue && this.lastDayChange.Value == midnightTs)
                return;

            this.lastDayChange = midnightTs;
            
            // 1. ROTATE ALL INSTRUMENTS FIRST
            // This finalizes the daily bars on the active instrument (stopTS becomes non-zero)
            foreach (var item in hashmap.Values)
            {
                item.daily.forceCloseAndRotate(midnightTs);
            }

            // 2. CHOOSE THE NEW ACTIVE INSTRUMENT
            // We do this before syncing so we know which history to pull into the 'Stitched' sink
            this.choseActiveInstrument(null);

            // 3. SYNC TO STITCHED
            // Now that ActiveInstrument.daily[1] is a closed bar for the day just ended,
            // synchTo will correctly find it as a candidate and push it into history.
            if (this.ActiveInstrument != null)
            {
                this.stitched.daily.synchTo(this.ActiveInstrument.daily);
            }
        }

        /// <summary>
        /// Called when an instrument has expired and should be removed from the subscription feed.
        /// This is typically called after the last trade of an expiring futures contract.
        /// </summary>
        public void handleInstrumentExpiration(long instrumentId)
        {
            if (!this.hashmap.TryGetValue(instrumentId, out var expiredInstrument))
                return;

            Log.info("HISTORY_MNG", $"Instrument ({instrumentId}) symbol ({expiredInstrument.symbol}) has expired on ({expiredInstrument.expiration.R()})");

            // If this was the active instrument, choose a new one before removing
            if (this._activeInstrument == instrumentId)
            {
                this.choseActiveInstrument(null);
            }

            // Remove from hashmap
            this.hashmap.Remove(instrumentId);
            
            // Clear cache if it was pointing to the expired instrument
            if (this.cached?.id == instrumentId)
                this.cached = null;

            Log.info("HISTORY_MNG", $"Removed expired instrument ({instrumentId}) from manager for asset ({this.asset.getFQSymbol()})");
        }

        public (int absorbed, int ignored) loadDataPoints(List<EXU> pData)
        {
            int absorbed = 0, ignored = 0;

            try
            {
                foreach (var row in pData)
                {
                    if ((row.type == EXU.TYPE.MOB || row.isTrade) && (last != null && row.id < last.id && row.IsBadTsRecv() == false))
                        throw new Exception($"Unordered reception last id ({last.id}) vs ({row.id})");

                    if (this.ingestUpdate(row, true))
                    {
                        absorbed++;
                    }
                    else
                    {
                        Log.warning("HISTORY", $"IGNORED ({row.GetType().Name}) with datetime ({row.serverTS.nanos()}) and sequence ({row.id})");
                        ignored++;
                    }
                }

                Counters.get().AbsorbedDps = absorbed;
                Counters.get().IgnoredDps = ignored;
            }
            catch (Exception e)
            {
                Log.error("HISTORY", $"Failed to loadDatapoints after ({absorbed}) items");
                throw e;
            }

            return (absorbed, ignored);
        }

        public void check()
        {
            Log.console("STITCHED -----------------");

            Log.console("ACTIVE -----------------");

            if (this.ActiveInstrument != null)
                this.ActiveInstrument.check();
            else
                Log.error("CHECK", "NO ActiveInstrument on this instrument");

            foreach (var i in this.hashmap.Values)
            {
                if (i.id != 0)
                {
                    Log.console($"I: {i.id}-----------------");
                    i.check();
                }
            }
        }
    }
}
