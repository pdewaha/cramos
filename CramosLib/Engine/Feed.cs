using System.Diagnostics.Metrics;
using System.Runtime.CompilerServices;
using Tensorflow;
using System.Text;

namespace Cramos
{
    public class Feed : IDataReceivable
    {
        public const bool ENABLE_PREFILTERING = false;

        public delegate void IFeedReceptionFunction(Asset x, Instrument i, EXU y);

        public static EXU.TYPE ALL = EXU.TYPE.STATISTICS | EXU.TYPE.TRADE | EXU.TYPE.MOB | EXU.TYPE.MBP1 | EXU.TYPE.STATUS | EXU.TYPE.DEFINITIONS;
        public static EXU.TYPE ALL_BUT_NOOB = EXU.TYPE.STATISTICS | EXU.TYPE.TRADE | EXU.TYPE.STATUS | EXU.TYPE.DEFINITIONS;
        public static EXU.TYPE ALL_NOOB_BUT_QUOTES = EXU.TYPE.STATISTICS | EXU.TYPE.TRADE | EXU.TYPE.MBP1 | EXU.TYPE.STATUS | EXU.TYPE.DEFINITIONS;

        protected ExchangeObserver observer;
        private Dictionary<(long asset, EXU.TYPE type), SortedList<int, IFeedReceiver>> subscribers;
        private volatile Dictionary<(long asset, EXU.TYPE), IFeedReceptionFunction[]> optSubscribers;
        private Dictionary<long, EXU.TYPE> assetTypesMap;
        private List<IReceivable> receivers;
        private bool profile;
        public Dictionary<IFeedReceiver, Dictionary<EXU.TYPE, int>> counters;

        // Registry for dynamic instrument discovery
        private List<(AssetPolicy policy, IFeedReceiver receiver, EXU.TYPE feedType, EXU.TYPE subscriptions)> subscriptionRegistry;
        private object rebuildLock = new object();

        private long? lastTimeindex;
        private Run run;

        private Cramos cramos => Cramos.get();  

        public EXU.TYPE feeds => throw new NotImplementedException();


        // FXTODO      current.setDataSet(true);

        public static Feed Instance { get; } = new Feed();

        public Feed()
        {
            this.observer = new ExchangeObserver();
            this.assetTypesMap = new Dictionary<long, EXU.TYPE>();
            this.subscribers = new Dictionary<(long asset, EXU.TYPE type), SortedList<int, IFeedReceiver>>();
            this.receivers = new List<IReceivable>();
            this.counters = new Dictionary<IFeedReceiver, Dictionary<EXU.TYPE, int>>();
            this.optSubscribers = new Dictionary<(long asset, EXU.TYPE), IFeedReceptionFunction[]>();
            this.subscriptionRegistry = new List<(AssetPolicy, IFeedReceiver, EXU.TYPE, EXU.TYPE)>();

            this.run = (this.cramos is Runner) ? (this.cramos as Runner).getRun() : null;
            this.profile = this.run.context.profile;
        }

    
       
        public bool receiveUpdate(iUpdate pUpdate)
        {
          
            foreach (var receiver in this.receivers)
                receiver.receiveUpdate(pUpdate);

            if (pUpdate is MaterializedHistoryEnded)
            {
                // Handle end-of-history event if needed
            }

            return true;
        }

        public Assets getAssets()
        {
            return this.cramos.getAssets().getUsingPolicy(this.assetTypesMap.Keys.Select(x => x.ToString()).ToArray());
        }

        public EXU.TYPE getTypesForAsset(Asset pAsset)
        {
            return assetTypesMap.TryGetValue(pAsset.id, out var types) ? types : ((EXU.TYPE)0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void receiveData(Asset pAsset, EXU pUpdate)
        {
            try
            {
                this.run.datapoints++;

                if (this.profile)
                    this.observer.register(pAsset, pUpdate);

                pAsset.receiveData(pUpdate, Settings.DEBUG_DISABLE_CANDLE_COMPUTATIONS == false);

                var instrument = pUpdate.instrument != 0 ? pAsset.getInstrument(pUpdate.instrument) : null;

                this.publishForHash(pAsset, instrument, pUpdate);

            }
            catch (Exception e)
            {
                Log.error("FEED", "Feed Data reception Exception (" + e.Message + ")" + e.StackTrace, e);
                throw e;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void publishForHash(Asset pAsset, Instrument pI, EXU pX)
        {
            // Single TryGetValue lookup instead of ContainsKey + indexer (HFT optimization)
            if (this.optSubscribers.TryGetValue((pAsset.id, pX.type), out var subscriptions) && subscriptions != null)
            {
                // Cache array length and reference locally for faster loop iteration
                var len = subscriptions.Length;
                for (int i = 0; i < len; i++)
                {
                    subscriptions[i](pAsset, pI, pX);
                }
            }
        }

        public void reset()
        {
            lock (this.rebuildLock)
            {
                this.assetTypesMap.Clear();
                this.receivers.Clear();
                this.optSubscribers = new Dictionary<(long asset, EXU.TYPE), IFeedReceptionFunction[]>();
                this.subscribers.Clear();
                this.subscriptionRegistry.Clear();
            }
        }

        public bool subscribe(int pPriority, AssetPolicy pPolicy, IFeedReceiver pSubscriber, EXU.TYPE pFeedType, EXU.TYPE pFeedTypeSubscriptions)
        {
            lock (this.rebuildLock)
            {
                var feedType = pFeedType.HasFlag(EXU.TYPE.MOB) ? pFeedType & ~EXU.TYPE.MBP1 : pFeedType;
                var subscribedFeedType = pFeedTypeSubscriptions.HasFlag(EXU.TYPE.MOB) ? pFeedTypeSubscriptions & ~EXU.TYPE.MBP1 : pFeedTypeSubscriptions;
                var assets = this.cramos.getAssets().getUsingPolicy(pPolicy).getSelected(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED);

                // Store in registry for dynamic discovery
                this.subscriptionRegistry.Add((pPolicy, pSubscriber, feedType, subscribedFeedType));

                // Wire up current assets
                this.WireAssetsToSubscriber(assets, pPriority, pSubscriber, feedType, subscribedFeedType);

                // Add to receivers if it implements IReceivable
                if (pSubscriber is IReceivable rcv && !this.receivers.Contains(rcv))
                    this.receivers.Add(rcv);

                // Rebuild the optimized dispatch table
                this.RebuildOptSubscribers();

                return true;
            }
        }

        private void WireAssetsToSubscriber(List<Asset> assets, int pPriority, IFeedReceiver pSubscriber, EXU.TYPE feedType, EXU.TYPE subscribedFeedType)
        {
            foreach (var asset in assets)
            {
                // Update asset types map
                if (!this.assetTypesMap.ContainsKey(asset.id))
                    this.assetTypesMap.Add(asset.id, feedType);
                else
                    this.assetTypesMap[asset.id] = this.assetTypesMap[asset.id] | feedType;

                // Subscribe to each individual flag
                foreach (var flag in subscribedFeedType.getActiveFlags().Cast<EXU.TYPE>())
                {
                    var hash = (asset.id, flag);
                    if (!this.subscribers.ContainsKey(hash))
                        this.subscribers.Add(hash, new SortedList<int, IFeedReceiver>());

                    this.subscribers[hash].Add(pPriority, pSubscriber);
                }

                // Enable metrics for this asset
                foreach (var instrument in asset.instrumentMng.getInstrumentHistories())
                    instrument.Value.metrics.enableFeeds(this.assetTypesMap[asset.id]);
            }
        }

        private void RebuildOptSubscribers()
        {
            // Atomic swap: build new dictionary, then replace old one
            var newOptSubscribers = new Dictionary<(long asset, EXU.TYPE), IFeedReceptionFunction[]>();

            foreach (var item in this.subscribers)
            {
                var delegates = new IFeedReceptionFunction[item.Value.Count];
                int idx = 0;
                foreach (var receiver in item.Value.Values)
                {
                    delegates[idx++] = receiver.receiveFeed;
                }
                newOptSubscribers.Add(item.Key, delegates);
            }

            // Atomic write (volatile field)
            this.optSubscribers = newOptSubscribers;
        }

        public List<EXU> filter(Asset pAsset, List<EXU> pXs)
        {
            if (ENABLE_PREFILTERING == false)
                return pXs;

            if (!this.assetTypesMap.TryGetValue(pAsset.id, out var allowedTypes))
                return pXs;

            var whitelist = allowedTypes.getActiveFlags().Cast<EXU.TYPE>();
            var newSet = pXs.Where(x => whitelist.Contains(x.type)).ToList();

            Log.debug("FEED", $"For asset ({pAsset.fqsymbol}) filtered ({pXs.Count}) down to ({newSet.Count})");

            return newSet;
        }

        public void log()
        {
            lock (this.rebuildLock)
            {
                var sb = new StringBuilder();
                sb.AppendLine("=== FEED SUBSCRIBERS BY ASSET AND TYPE ===");

                foreach (var item in this.subscribers)
                {
                    var asset = this.cramos.getAsset(item.Key.asset);
                    var models = string.Join(", ", item.Value.Values.Select(x => x.GetType().Name).Distinct());
                    sb.AppendLine($"Asset: {asset?.fqsymbol ?? "UNKNOWN"} | Type: {item.Key.type} | Models: {models}");
                }

                sb.AppendLine("\n=== FEED TYPES BY ASSET ===");

                foreach (var item in this.assetTypesMap)
                {
                    var asset = this.cramos.getAsset(item.Key);
                    var types = string.Join(", ", item.Value.getActiveFlags().Select(x => x.ToString()));
                    sb.AppendLine($"Asset: {asset?.fqsymbol ?? "UNKNOWN"} | Types: {types}");
                }

                sb.AppendLine("\n=== DATAPOINT COUNTERS BY MODEL ===");

                int totalDatapoints = 0;
                foreach (var entry in this.counters)
                {
                    var model = entry.Key as Model;
                    if (model == null) continue;

                    var dpSum = entry.Value.Values.Sum();
                    totalDatapoints += dpSum;

                    sb.AppendLine($"Model: {model.GetType().Name} ({model.label ?? "-"}) | Datapoints: {dpSum}");

                    foreach (var typeCount in entry.Value)
                    {
                        sb.AppendLine($"  └─ {typeCount.Key}: {typeCount.Value}");
                    }
                }

                sb.AppendLine($"\nTotal Datapoints: {totalDatapoints} across {this.counters.Count} models");

                Log.info("FEED", sb.ToString());
            }
        }

        public void countFor(IFeedReceiver pR, EXU.TYPE pType)
        {
            if (!this.counters.TryGetValue(pR, out var modelCounters))
            {
                modelCounters = new Dictionary<EXU.TYPE, int>();
                this.counters.Add(pR, modelCounters);
            }

            if (!modelCounters.TryGetValue(pType, out var count))
                modelCounters.Add(pType, 0);

            modelCounters[pType]++;
        }
    }
}