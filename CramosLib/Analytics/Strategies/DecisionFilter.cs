using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Cramos;

namespace Cramos 
{
    public class DecisionFilter : IReceivable 
    {
        private UniqueAssetStrategy strategy;
        private DateTimeOffset? tradingSuspendedTill;
        private DateTimeOffset? warmupDeadline;
        private DateTimeOffset? lastProposition;
        private bool warmUpFilterAllowed;
        private Counters counters;
        public (ulong seq, long ticks)? lastCheckpoint;
        private Cramos cramos;

        public DecisionFilter(UniqueAssetStrategy pStrategy, bool pExecuteWarmFilter)
        {
            strategy = pStrategy;
            warmUpFilterAllowed = pExecuteWarmFilter;
            counters = Counters.get();
            this.cramos = Cramos.get();
        }

        public void suspendUntil(DateTimeOffset pTS)
        {
            if (pTS > Cramos.Now())
                tradingSuspendedTill = pTS;

        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool allowDecision(Asset pAsset, EXU pEXU, bool pCheckValidity = true)
        {
            var now = Cramos.Now();

            if (pCheckValidity)
            {
                if (pAsset.hasFlags(Asset.FLAGS.TRADING) == false)
                {
                    Counters.get().filterNonTrading++;
                    Log.debug("FILTER", "Filtered, for asset (" + pAsset.fqsymbol + ") as we are not in trading mode");
                    return false;
                }

                if (warmUpFilterAllowed && (warmupDeadline.HasValue == false || now < warmupDeadline.Value))
                {
                    //Log.info("TEST", "########!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!");

                    if (warmupDeadline.HasValue == false)
                        warmupDeadline = now.AddSeconds(Settings.NO_TRADING_WARMUP);

                    Counters.get().filterWarmUp++;

                    Log.debug("FILTER", "Filtered, for asset (" + pAsset.fqsymbol + ") as we are currently warming up");

                    return false;
                }/*

                if (((Settings.CHECK_ALWAYS_DEPTH && pAsset.history.checkForCompleteness(false, false, false) == false)/* || pAsset.history.trades[0].isComputedUpToDate(Settings.COMPUTER_VERSION) == false*//*))
                {
                    Counters.get().filterComputedBad++;
                    throw new DatapointBufferTooSmall("Failed isComputedUpToDateTest");
                }*/

                if (isRequestValid(pAsset, pEXU) == false)
                {
                    //  Log.debug("FILTER", "Filtered, as trade of asset (" + pAsset.fqsymbol + ") doesn't align to sequence");
                    Counters.get().filterInvalidRQ++;
                    return false;
                }
            }

            if (strategy.agent.isInCorruptionPeriod())
            {
                Counters.get().filteredByCorruptionCoolOff++;
                return false;
            }

            if (tradingSuspendedTill.HasValue && tradingSuspendedTill.Value > now)
            {
                Counters.get().filterDueToSuspension++;
                //Log.debug("FILTER", "Filtered, for asset (" + pAsset.fqsymbol + ") as we are currently supsended");
                return false;
            }

            var latency = 999d; //Double.IsNaN(pPad.strategy.parameters.maxlatency.First())==false ? pPad.strategy.parameters.maxlatency.First() : Cramos.get().config.maxLatency;
            var measure = (now - pEXU.serverDateTime).TotalSeconds;

            if (measure > latency)
            {
                Log.info("FILTER", "Latency (" + pAsset.fqsymbol + ") too big (" + measure.R() + ") vs allowed (" + latency.R() + ")");
                //Cramos.get().progressTick("L");
                Counters.get().filterBadLatency++;
                return false;
            }

            if (lastProposition.HasValue && (now - lastProposition.Value).TotalMilliseconds < Settings.DECIDER_PROPOSITION_COOL_OFF)
            {
                Counters.get().filterPropCoolOff++;
                Log.debug("FILTER", "Filtered, as asset (" + pAsset.fqsymbol + ") must cool off");
                return false;
            }


            return true;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool isRequestValid(Asset pAsset, EXU pTrade)
        {
            if (pTrade == null)
                return false;

            if (lastCheckpoint.HasValue && lastCheckpoint.Value.ticks > pTrade.serverDateTime.Ticks)
                return false;

            if (lastCheckpoint.HasValue && lastCheckpoint.Value.ticks == pTrade.serverDateTime.Ticks && lastCheckpoint.Value.seq >= pTrade.id)
                return false;

            lastCheckpoint = (pTrade.id, pTrade.serverDateTime.Ticks);

            return true;
        }

        public bool receiveUpdate(iUpdate pUpdate)
        {

            if (pUpdate is SuspendTradingUpdate)
            {
                var update = pUpdate as SuspendTradingUpdate;

                if (update.duration > 0)
                {
                    Log.info("DECISIONFILTER", "Suspending trading for (" + update.duration + "s) due to (" + update.reason + ")");
                    this.suspendUntil(Cramos.Now().AddSeconds(update.duration));
                }
            }

            return true;
        }
    }
}
