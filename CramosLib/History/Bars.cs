using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using static Cramos.Bars;

namespace Cramos
{
    /// <summary>
    /// Defines the logic for a specific bar type.
    /// </summary>
    public interface IBarStrategy
    {
        string Name { get; }
        // The logic for adding to the accumulator
        void PreIngest(EXU update, ref double accumulator);
        // The logic for checking if a split is required
        bool ShouldSplit(Bar current, EXU update, ref double accumulator);
    }

    [JsonConverter(typeof(BarsConverter))]
    public partial class Bars : PreAllocatedRingBuffer<Bar>
    {
        private readonly IBarStrategy _strategy;
        private double _currentAccumulator = 0;
        private RunningBarMetrics _runningMetrics;

        /// <summary>
        /// Initializes a new Resampler.
        /// </summary>
        /// <param name="strategy">The logic for bar generation.</param>
        /// <param name="prepareFirstBar">If true, starts a dummy 'Head' at index 0. Set to false if you plan to call synchTo immediately.</param>
        public Bars(IBarStrategy strategy, bool prepareFirstBar = true)
            : base(Settings.BARS_DEPTH, preAllocate: true)
        {
            _strategy = strategy;
            this._runningMetrics = new RunningBarMetrics(Settings.PREALLOCATED_MICROMETRICS);

            if (prepareFirstBar)
            {
                // Start the first bar immediately from the pre-allocated pool
                var firstBar = base.GetNextForOverwrite();
                firstBar.Reset(0, 0);
                base.Advance();
            }
        }



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void TransferMetrics(Bar source, Bar target)
        {
            if (source.metrics == null || target.metrics == null) return;

            int len = Math.Min(source.metrics.Length, target.metrics.Length);
            for (int i = 0; i < len; i++)
            {
                ref var src = ref source.metrics[i];
                ref var tgt = ref target.metrics[i];

                tgt.Count = src.Count;
                tgt.Mean = src.Mean;
                tgt.Variance = src.Variance;
                tgt.StandardDeviation = src.StandardDeviation;
                tgt.Skewness = src.Skewness;
                tgt.Kurtosis = src.Kurtosis;
                tgt.Maximum = src.Maximum;
                tgt.Minimum = src.Minimum;
            }
        }

        /// <summary>
        /// Manually closes the current bar and opens a new one at a specific time.
        /// Ideal for session boundaries (Midnight) or scheduled rotations.
        /// </summary>
        public void forceCloseAndRotate(long pClosingTs, double pLastPrice = 0)
        {
            if (this.Count() == 0)
            {
                var first = base.GetNextForOverwrite();
                first.Reset(pClosingTs, pLastPrice);
                base.Advance();
                return;
            }

            // GUARD: Prevent double rotation if a tick or sync already handled the boundary
            if (Head.startTS >= pClosingTs) return;

            if (pLastPrice <= 0)
            {
                if (Head.Close > 0) pLastPrice = Head.Close;
                else if (this.Count() > 1) pLastPrice = this[1].Close;
            }

            var bar = Head;
            UpdateOHLC(bar, pLastPrice, pClosingTs);
            bar.stopTS = pClosingTs;

            if (bar.startTS > 0)
                bar.duration = Math.Max(0.000001, (bar.stopTS - bar.startTS) / 1_000_000_000.0);

            this._runningMetrics.SnapshotInto(bar);
            this._runningMetrics.Reset();

            var nextBar = base.GetNextForOverwrite();
            nextBar.Reset(pClosingTs, pLastPrice);

            base.Advance();
            this._currentAccumulator = 0;
        }
        /// <summary>
        /// Simplified Synchronization: Takes the last closed bar and mirrors the current Head.
        /// </summary>
        public void synchTo(Bars pBars)
        {
                        
            if (pBars == null || pBars.Count() < 2) return;

            // Source usually has index 0 as 'Open' and index 1 as 'Last Closed'.
            var srcClosed = pBars.get(1);


            // If this buffer is fresh (only has the constructor's dummy at startTS 0), overwrite it.
            bool isDummyHead = (this.Count() == 1 && Head.startTS == 0);
            
                var target = isDummyHead ? Head : base.GetNextForOverwrite();
            
            

            target.Open = srcClosed.Open;
            target.High = srcClosed.High;
            target.Low = srcClosed.Low;
            target.Close = srcClosed.Close;
            target.startTS = srcClosed.startTS;
            target.stopTS = srcClosed.stopTS;
            target.duration = srcClosed.duration;
            target.Trades = srcClosed.Trades;
            TransferMetrics(srcClosed, target);

            if (!isDummyHead) base.Advance();

            Log.console("Advancing");
        }


        public bool ingestUpdate(Asset pAsset, Instrument pI, EXU pEXU)
        {
            if (this.Count() == 0)
            {
                var f = base.GetNextForOverwrite();
                f.Reset(pEXU.serverTS, pEXU.price);
                base.Advance();
            }

            bool spawnedAtLeastOneBar = false;
            Head.Trades++;

            _strategy.PreIngest(pEXU, ref _currentAccumulator);

            while (_strategy.ShouldSplit(Head, pEXU, ref _currentAccumulator))
            {
                var bar = Head;
                UpdateOHLC(bar, pEXU.price, pEXU.serverTS);
                bar.stopTS = pEXU.serverTS;
                bar.duration = Math.Max(0.000001, (bar.stopTS - bar.startTS) / 1_000_000_000.0);

                this._runningMetrics.SnapshotInto(bar);
                this._runningMetrics.Reset();

                var nextBar = base.GetNextForOverwrite();
                nextBar.Reset(pEXU.serverTS, pEXU.price);

                if (_currentAccumulator > 0) TransferMetrics(bar, nextBar);

                base.Advance();
                spawnedAtLeastOneBar = true;
            }

            UpdateOHLC(Head, pEXU.price, pEXU.serverTS);
            return spawnedAtLeastOneBar;
        }

        public Bar get(int i) => base[i];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void pushMetric(MicroMetric.ID pID, double pV) => this._runningMetrics.push(pID, pV);

        private void UpdateOHLC(Bar bar, double price, long pTS)
        {
            if (bar.Open == 0)
            {
                bar.startTS = pTS;
                bar.Open = price;
                bar.High = price;
                bar.Low = price;
            }
            if (price > bar.High) bar.High = price;
            if (price < bar.Low) bar.Low = price;
            bar.Close = price;
        }
    
    #region Built-in Strategies

    public class DollarStrategy : IBarStrategy
        {
            public string Name => "Dollar";
            public double Threshold;
            public double Multiplier;

            public DollarStrategy() { }
            public DollarStrategy(double threshold, double multiplier) { Threshold = threshold; Multiplier = multiplier; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void PreIngest(EXU u, ref double acc) => acc += (u.price * u.size * Multiplier);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool ShouldSplit(Bar b, EXU u, ref double acc)
            {
                if (acc >= Threshold) { acc -= Threshold; return true; }
                return false;
            }
        }

        public class VolumeStrategy : IBarStrategy
        {
            public string Name => "Volume";
            public double Threshold;

            public VolumeStrategy() { }
            public VolumeStrategy(double threshold) => Threshold = threshold;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void PreIngest(EXU u, ref double acc) => acc += u.size;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool ShouldSplit(Bar b, EXU u, ref double acc)
            {
                if (acc >= Threshold) { acc -= Threshold; return true; }
                return false;
            }
        }

        public class TimeStrategy : IBarStrategy
        {
            public string Name => "Time";
            public long IntervalNanos;

            public TimeStrategy() { }
            public TimeStrategy(long seconds) => IntervalNanos = seconds * 1_000_000_000L;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void PreIngest(EXU u, ref double acc) { }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool ShouldSplit(Bar b, EXU u, ref double acc)
            {
                if (b.startTS == 0) return false;
                return (u.serverTS / IntervalNanos) > (b.startTS / IntervalNanos);
            }
        }

        public class TickStrategy : IBarStrategy
        {
            public string Name => "Tick";
            public int Count;

            public TickStrategy() { }
            public TickStrategy(int count) => Count = count;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void PreIngest(EXU u, ref double acc) => acc += 1;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool ShouldSplit(Bar b, EXU u, ref double acc)
            {
                if (acc >= Count) { acc -= Count; return true; }
                return false;
            }
        }

        public class RenkoStrategy : IBarStrategy
        {
            public string Name => "Renko";
            public double BrickSize;

            public RenkoStrategy() { }
            public RenkoStrategy(double brickSize) => BrickSize = brickSize;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void PreIngest(EXU u, ref double acc) { }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool ShouldSplit(Bar b, EXU u, ref double acc) => Math.Abs(u.price - b.Open) >= BrickSize;
        }

        #endregion
    }

}