using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    /// <summary>
    /// Marks a property as a compilable feature for ML pipelines.
    /// Used by FeatureHelper to discover properties that should be included in the feature vector.
    /// </summary>
    

    /// <summary>
    /// Unified feature compilation from one or more UnifiedModelDiscovery instances.
    /// Supports aggregating multiple strategy discoveries for parallel hyperparameter evaluation.
    /// 
    /// ONLY handles feature getter compilation for ML pipelines (reads already-updated properties).
    /// IFeedReceiver dispatch (writing/updating properties) is handled separately by Feed class.
    /// </summary>
    public class CompiledFeatureSet
    {
        private List<string> featureNamesList;
        private List<Func<double>> featureGettersList;
        private List<UnifiedModelDiscovery.ReceiverBinding> sourceBindingsList;
        private Dictionary<string, int> nameToIndexMap;

        /// <summary>
        /// Hierarchical feature names: "StrategyId_ContainerLabel_PropertyName"
        /// </summary>
        public string[] featureNames { get; private set; }

        /// <summary>
        /// Compiled parameterless getter functions in same order as featureNames
        /// </summary>
        public Func<double>[] featureGetters { get; private set; }

        /// <summary>
        /// Working buffer for ML vector population (pre-allocated once)
        /// </summary>
        public double[] featureVector { get; private set; }

        /// <summary>
        /// Metadata: feature index → source ReceiverBinding (for debugging/introspection)
        /// </summary>
        public UnifiedModelDiscovery.ReceiverBinding[] sourceBindings { get; private set; }

        public int FeatureCount => featureNames?.Length ?? 0;
        public bool IsCompiled => featureNames != null;

        public CompiledFeatureSet()
        {
            this.featureNamesList = new List<string>();
            this.featureGettersList = new List<Func<double>>();
            this.sourceBindingsList = new List<UnifiedModelDiscovery.ReceiverBinding>();
            this.nameToIndexMap = new Dictionary<string, int>();
        }

        /// <summary>
        /// Add all discovered features from a UnifiedModelDiscovery instance.
        /// strategyId becomes the top-level namespace prefix: "StrategyId_ReceiverLabel_FeatureName"
        /// Must call Compile() after adding all discoveries.
        /// </summary>
        public void AddDiscovery(string pStrategyId, List<UnifiedModelDiscovery.ReceiverBinding> pReceiverBindings)
        {
            if (IsCompiled)
                throw new InvalidOperationException("Cannot add discoveries after Compile(). Create a new CompiledFeatureSet.");

            if (string.IsNullOrWhiteSpace(pStrategyId))
                throw new ArgumentException("Strategy ID cannot be empty");

            // Iterate through all receiver bindings and extract their [Feature()] properties
            foreach (var binding in pReceiverBindings.Where(b => b.featureGetters != null && b.featureGetters.Length > 0))
            {
                // Build hierarchical name: StrategyId_BindingLabel
                string baseLabel = pStrategyId + "_" + binding.label;

                for (int i = 0; i < binding.featureGetters.Length; i++)
                {
                    // Full hierarchical name: StrategyId_Container_NestedContainer_PropertyName
                    string fullName = baseLabel + "_" + binding.featureNames[i];

                    // Check for collision (same name from different sources - warn but allow)
                    if (nameToIndexMap.ContainsKey(fullName))
                    {
                        Log.warning("CompiledFeatureSet",
                            $"Duplicate feature name detected: '{fullName}'. This may indicate configuration issues.");
                        continue;  // Skip duplicate
                    }

                    int currentIndex = featureNamesList.Count;
                    featureNamesList.Add(fullName);
                    featureGettersList.Add(binding.featureGetters[i]);
                    sourceBindingsList.Add(binding);
                    nameToIndexMap[fullName] = currentIndex;
                }
            }

            Log.info("CompiledFeatureSet", $"Added discovery '{pStrategyId}': +{featureNamesList.Count} total features");
        }

        /// <summary>
        /// Finalize the feature set after all discoveries have been added.
        /// Pre-allocates the feature vector for the hot loop.
        /// </summary>
        public void Compile()
        {
            if (IsCompiled)
                throw new InvalidOperationException("Already compiled");

            if (featureNamesList.Count == 0)
                throw new InvalidOperationException("No features discovered. Did you call AddDiscovery()?");

            // Convert lists to arrays
            this.featureNames = featureNamesList.ToArray();
            this.featureGetters = featureGettersList.ToArray();
            this.sourceBindings = sourceBindingsList.ToArray();
            this.featureVector = new double[featureNames.Length];

            Log.info("CompiledFeatureSet",
                $"Compiled feature set: {FeatureCount} features ready for ML pipeline");
        }

        /// <summary>
        /// Populate the feature vector from already-updated container properties.
        /// Called at prediction time (NOT in hot loop - only when making predictions).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void PopulateFeatures()
        {
            if (!IsCompiled)
                throw new InvalidOperationException("Must call Compile() before populating features");

            for (int i = 0; i < featureGetters.Length; i++)
            {
                featureVector[i] = featureGetters[i]();  // NO parameters - just read
            }
        }

        /// <summary>
        /// Get feature index by hierarchical name (e.g., "StrategyA_OrderBook_Analyzer_BidSpread")
        /// </summary>
        public int GetFeatureIndex(string pHierarchicalName)
        {
            if (!nameToIndexMap.TryGetValue(pHierarchicalName, out int index))
                return -1;
            return index;
        }

        /// <summary>
        /// Get all features for a specific strategy
        /// </summary>
        public string[] GetStrategyFeatures(string pStrategyId)
        {
            string prefix = pStrategyId + "_";
            return featureNames
                .Where(f => f.StartsWith(prefix))
                .ToArray();
        }

        /// <summary>
        /// Get feature names grouped by container
        /// </summary>
        public Dictionary<string, string[]> GetFeaturesByContainer(string pStrategyId)
        {
            var result = new Dictionary<string, string[]>();
            var strategyFeatures = GetStrategyFeatures(pStrategyId);

            foreach (var feature in strategyFeatures)
            {
                // Extract container label: StrategyId_ContainerLabel_PropertyName
                var parts = feature.Split('_');
                if (parts.Length < 3)
                    continue;

                // Reconstruct container label (join everything except first and last parts)
                string containerLabel = string.Join("_", parts.Skip(1).SkipLast(1));

                if (!result.ContainsKey(containerLabel))
                    result[containerLabel] = new string[] { };

                result[containerLabel] = result[containerLabel].Concat(new[] { feature }).ToArray();
            }

            return result;
        }

        /// <summary>
        /// Introspection: Print all discovered features grouped by strategy and container
        /// </summary>
        public void PrintFeatureReport()
        {
            if (!IsCompiled)
            {
                Log.console("Feature set not compiled yet");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("\n╔════════════════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║                         COMPILED FEATURE SET REPORT                            ║");
            sb.AppendLine("╚════════════════════════════════════════════════════════════════════════════════╝");
            sb.AppendLine($"\nTotal Features: {FeatureCount}\n");

            // Group by strategy (top-level prefix)
            var strategies = featureNames
                .Select(f => f.Split('_')[0])
                .Distinct()
                .OrderBy(s => s);

            foreach (var strategy in strategies)
            {
                var strategyFeatures = GetStrategyFeatures(strategy);
                sb.AppendLine($"Strategy '{strategy}': {strategyFeatures.Length} features");

                var byContainer = GetFeaturesByContainer(strategy);
                foreach (var container in byContainer.OrderBy(x => x.Key))
                {
                    sb.AppendLine($"  ├─ {container.Key} ({container.Value.Length})");
                    foreach (var feat in container.Value.Take(5))
                    {
                        sb.AppendLine($"  │  ├─ {feat}");
                    }
                    if (container.Value.Length > 5)
                        sb.AppendLine($"  │  └─ ... and {container.Value.Length - 5} more");
                }
                sb.AppendLine();
            }

            Log.console(sb.ToString());
        }


        public void print()
        {
            Log.console($"Features: {string.Join("\n", this.featureNames.Zip(this.featureVector, (name, val) => $"{name}={val:F2}"))}...");
        }
    }

}