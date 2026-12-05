using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    /// <summary>
    /// Unified discovery engine that traverses a root Model/Strategy object and:
    /// 1. Builds a tree of Models
    /// 2. Discovers all Feature Containers and their [Feature()] properties
    /// 3. Compiles all receivers into optimized dispatch tables for Feed
    /// 4. Compiles feature getters for ML pipeline (CompiledFeatureSet integration)
    /// 5. Wires everything to Feed automatically
    /// </summary>
    public class UnifiedModelDiscovery
    {
        /// <summary>
        /// Internal discovery tree node (replaces ModelRegistry.pad)
        /// </summary>
        public class DiscoveryNode
        {
            public List<DiscoveryNode> children;
            public List<DiscoveryNode> owners;
            public string label;
            public Model model;
            public int priority;
            public int hash;

            public DiscoveryNode()
            {
                this.children = new List<DiscoveryNode>();
                this.owners = new List<DiscoveryNode>();
            }

            public string description => owners.Count == 0
                ? model?.GetType().Name ?? "Unknown"
                : (label ?? model?.GetType().Name ?? "Unknown") + "#" + priority;
        }

        /// <summary>
        /// Represents a single receiver function binding (Model or FeatureContainer)
        /// </summary>
        public class ReceiverBinding
        {
            public IFeedReceiver receiver;
            public Asset asset;
            public Instrument instrument;
            public EXU.TYPE feedType;
            public EXU.TYPE actualFeedType;
            public EXU.TYPE triggers;
            public int priority;
            public string label;
            public DiscoveryNode treeNode;
            public IFeatureContainer parentContainer;

            public Func<double>[] featureGetters;
            public string[] featureNames;
        }

        private Dictionary<object, DiscoveryNode> discoveredTree;
        private List<ReceiverBinding> allReceivers;
        private Feed feed;

        public UnifiedModelDiscovery()
        {
            this.discoveredTree = new Dictionary<object, DiscoveryNode>();
            this.allReceivers = new List<ReceiverBinding>();
        }

        /// <summary>
        /// Auto-discover the entire model tree and wire to Feed
        /// Optionally register models to ModelRegistry for later access
        /// </summary>
        public DiscoveryNode DiscoverAndRegister(
            string pLabel,
            object pRootModel,
            Feed pFeed,
            ModelRegistry pRegistry = null,
            AssetPolicy pPolicy = null)
        {
            if (pRootModel == null)
                throw new ArgumentNullException(nameof(pRootModel));

            this.feed = pFeed;

            var rootNode = this.DiscoverTreeRecursive(pLabel, pRootModel, null, 0, pPolicy);
            this.InitializeAllModels(rootNode);
            this.WireAllReceiversToFeed();

            // Register discovered models if registry provided
            if (pRegistry != null)
                this.RegisterDiscoveredModels(rootNode, pRegistry);

            Log.info("UnifiedDiscovery", $"Discovered tree rooted at {pLabel}: {this.discoveredTree.Count} models, {this.allReceivers.Count} receivers, {this.allReceivers.Sum(r => r.featureGetters?.Length ?? 0)} features");

            return rootNode;
        }

        private void RegisterDiscoveredModels(DiscoveryNode pNode, ModelRegistry pRegistry)
        {
            if (pNode.model != null)
                pRegistry.RegisterModel(pNode.label, pNode.model);

            foreach (var child in pNode.children)
                this.RegisterDiscoveredModels(child, pRegistry);
        }

        private DiscoveryNode DiscoverTreeRecursive(string pLabel, object pCurrent, DiscoveryNode pOwner, int pDepth, AssetPolicy pPolicy)
        {
            // Avoid double-discovery
            if (this.discoveredTree.ContainsKey(pCurrent))
                return this.discoveredTree[pCurrent];

            // Create tree node
            var node = new DiscoveryNode
            {
                label = pLabel,
                model = pCurrent as Model,
                owners = pOwner != null ? new List<DiscoveryNode> { pOwner } : new List<DiscoveryNode>(),
                hash = (pCurrent as Model)?.hash() ?? pCurrent.GetHashCode(),
                priority = 0
            };

            this.discoveredTree[pCurrent] = node;
            node.priority = CalculatePriority(pOwner, pDepth);

            // Inherit policy if not set
            if (node.model != null && node.model.policy.isEmpty && pPolicy != null)
                node.model.policy.Merge(pPolicy);

            // Call init() for Models BEFORE discovering children/containers
            if (pCurrent is Model modelInit)
            {
                try
                {
                    modelInit.init();
                    Log.debug("UnifiedDiscovery", $"Initialized: {pLabel} (Priority: {node.priority})");
                }
                catch (Exception ex)
                {
                    Log.error("UnifiedDiscovery", $"Failed to initialize {pLabel}: {ex.Message}");
                    throw;
                }
            }

            int receiverIndex = 0;

            // Step 1: Find child Models (sub-strategies)
            var modelProperties = pCurrent.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => typeof(Model).IsAssignableFrom(p.PropertyType) && p.PropertyType != typeof(Model));

            foreach (var modelProp in modelProperties)
            {
                var childModel = modelProp.GetValue(pCurrent) as Model;
                if (childModel != null)
                {
                    var childNode = this.DiscoverTreeRecursive(
                        pLabel + "_" + modelProp.Name,
                        childModel,
                        node,
                        pDepth + 1,
                        node.model?.policy ?? pPolicy
                    );

                    node.children.Add(childNode);
                    receiverIndex++;
                }
                else
                {
                    Log.warning("UnifiedDiscovery", $"Child model property '{modelProp.Name}' on {pCurrent.GetType().Name} is null - ensure it's initialized in init()");
                }
            }

            // Step 2: Find Feature Containers
            var featureContainerProperties = pCurrent.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => typeof(IFeatureContainer).IsAssignableFrom(p.PropertyType));

            foreach (var fcProp in featureContainerProperties)
            {
                var container = fcProp.GetValue(pCurrent) as IFeatureContainer;
                if (container != null)
                {
                    // Skip if this container is actually a Model
                    if (container is Model)
                    {
                        Log.debug("UnifiedDiscovery", $"Skipping {fcProp.Name} - it's a Model, not a pure feature container");
                        continue;
                    }

                    int fcPriority = node.priority - (1000 + (receiverIndex * 10));
                    var compiledFeatures = CompileFeaturesForContainer(container, pLabel + "_" + fcProp.Name);

                    this.allReceivers.Add(new ReceiverBinding
                    {
                        receiver = container as IFeedReceiver,
                        feedType = container.feeds,
                        triggers = container.triggers,
                        priority = fcPriority,
                        label = pLabel + "_" + fcProp.Name,
                        treeNode = node,
                        featureGetters = compiledFeatures.getters,
                        featureNames = compiledFeatures.names
                    });

                    DiscoverNestedFeatureContainers(container, pLabel + "_" + fcProp.Name, node, fcPriority, pPolicy);
                    receiverIndex++;
                }
                else
                {
                    Log.warning("UnifiedDiscovery", $"Feature container property '{fcProp.Name}' on {pCurrent.GetType().Name} is null - ensure it's initialized in init()");
                }
            }

            // Step 3: Register model as receiver
            if (pCurrent is IFeedReceiver feedReceiver && pCurrent is Model)
            {
                var modelAsReceiver = pCurrent as Model;
                var modelFeatures = CompileFeaturesForContainer(modelAsReceiver, pLabel);

                this.allReceivers.Add(new ReceiverBinding
                {
                    receiver = feedReceiver,
                    feedType = modelAsReceiver?.feeds ?? ((EXU.TYPE)0),
                    triggers = modelAsReceiver?.triggers ?? ((EXU.TYPE)0),
                    priority = node.priority,
                    label = pLabel,
                    treeNode = node,
                    featureGetters = modelFeatures.getters,
                    featureNames = modelFeatures.names
                });
            }

            return node;
        }

        private (Func<double>[] getters, string[] names) CompileFeaturesForContainer(IFeatureContainer pContainer, string pContainerLabel)
        {
            try
            {
                var discoveredFeatures = FeatureHelper.getFeatures(pContainer, null, 0, false);

                if (discoveredFeatures == null || discoveredFeatures.Count == 0)
                    return (null, null);

                var activeFeatures = discoveredFeatures
                    .Where(x => !x.hidden && x.func != null)
                    .ToList();

                if (activeFeatures.Count == 0)
                    return (null, null);

                var getters = new List<Func<double>>();
                var names = new List<string>();

                foreach (var entry in activeFeatures)
                {
  //                  var feedFunc = entry.func;
//                    Func<double> getter = () => feedFunc(null, null, null);
                    getters.Add(entry.simpleGetter);

                    names.Add(entry.name);
                }

                Log.debug("UnifiedDiscovery", $"Compiled {getters.Count} features from {pContainerLabel}");
                return (getters.ToArray(), names.ToArray());
            }
            catch (Exception ex)
            {
                Log.error("UnifiedDiscovery", $"Failed to compile features for {pContainerLabel}: {ex.Message}");
                return (null, null);
            }
        }

        private void DiscoverNestedFeatureContainers(IFeatureContainer pContainer, string pLabel, DiscoveryNode pOwnerNode, int pParentPriority, AssetPolicy pPolicy)
        {
            var nestedContainerProperties = pContainer.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => typeof(IFeatureContainer).IsAssignableFrom(p.PropertyType)
                    && p.GetCustomAttribute<FeatureAttribute>() == null);

            int nestedIndex = 0;
            foreach (var nestedProp in nestedContainerProperties)
            {
                var nestedContainer = nestedProp.GetValue(pContainer) as IFeatureContainer;
                if (nestedContainer != null)
                {
                    int nestedPriority = pParentPriority - (100 + (nestedIndex * 10));
                    string nestedLabel = pLabel + "_" + nestedProp.Name;
                    var compiledFeatures = CompileFeaturesForContainer(nestedContainer, nestedLabel);

                    this.allReceivers.Add(new ReceiverBinding
                    {
                        receiver = nestedContainer as IFeedReceiver,
                        feedType = nestedContainer.feeds,
                        triggers = nestedContainer.triggers,
                        priority = nestedPriority,
                        label = nestedLabel,
                        treeNode = pOwnerNode,
                        parentContainer = pContainer,
                        featureGetters = compiledFeatures.getters,
                        featureNames = compiledFeatures.names
                    });

                    DiscoverNestedFeatureContainers(nestedContainer, nestedLabel, pOwnerNode, nestedPriority, pPolicy);
                    nestedIndex++;
                }
            }
        }

        private int CalculatePriority(DiscoveryNode pOwner, int pDepth)
        {
            if (pOwner == null)
                return 1000000000;

            int siblingCount = this.discoveredTree.Values.Count(x => x.owners.Any(o => o == pOwner)) - 1;
            return pOwner.priority - (1000 + (Math.Max(0, siblingCount) * 10));
        }

        private void InitializeAllModels(DiscoveryNode pRootNode)
        {
            foreach (var node in this.discoveredTree.Values)
            {
                if (node.model != null)
                {
                    node.model.label = node.label;
                    node.model.init();
                }
            }
        }

        private void WireAllReceiversToFeed()
        {
            foreach (var binding in this.allReceivers.OrderByDescending(x => x.priority))
            {
                var container = binding.receiver as IFeatureContainer;
                
                if (container != null)
                {
                    var parentModel = binding.treeNode?.model;
                    var parentFeeds = parentModel?.feeds ?? binding.feedType;
                    var parentPolicy = parentModel?.policy ?? new AssetPolicy("*");
                    var parentTriggers = parentModel?.triggers ?? binding.triggers;  // ← Inherit parent triggers
                    
                    binding.actualFeedType = parentFeeds;
                    this.feed.subscribe(binding.priority, parentPolicy, binding.receiver, 
                        parentFeeds, parentTriggers);  // ← Use inherited triggers
                }
            }

            Log.info("UnifiedDiscovery", $"Wired {this.allReceivers.Count} receivers to Feed");
        }

        public List<ReceiverBinding> GetAllReceivers() => new List<ReceiverBinding>(this.allReceivers);
        public Dictionary<object, DiscoveryNode> GetDiscoveredTree() => this.discoveredTree;

        public void PrintDiscoveryTree()
        {
            var sb = new StringBuilder();
            sb.AppendLine("\n╔════════════════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║                    UNIFIED MODEL DISCOVERY TREE STRUCTURE                        ║");
            sb.AppendLine("╚════════════════════════════════════════════════════════════════════════════════╝");

            var roots = this.discoveredTree.Values
                .Where(x => x.owners.Count == 0)
                .OrderByDescending(x => x.priority)
                .ToList();

            if (roots.Count == 0)
            {
                Log.console("No root models found in discovery tree");
                return;
            }

            foreach (var root in roots)
            {
                var vizRoot = this.BuildVisualizationTree(root);
                this.PrintVisualizationNode(vizRoot, sb, "");
            }

            sb.AppendLine("\n╔════════════════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║                         FEED RECEIVER SUMMARY                                  ║");
            sb.AppendLine("╚════════════════════════════════════════════════════════════════════════════════╝");

            var receiversByType = this.allReceivers
                .GroupBy(x => x.receiver?.GetType().Name ?? "Unknown")
                .OrderByDescending(x => x.Count());

            sb.AppendLine($"\nTotal Receivers: {this.allReceivers.Count}\n");

            foreach (var group in receiversByType)
            {
                sb.AppendLine($"  {group.Key}: {group.Count()} receivers");
                foreach (var receiver in group.OrderByDescending(x => x.priority).Take(5))
                {
                    var featureCount = receiver.featureGetters?.Length ?? 0;
                    sb.AppendLine($"    ├─ {receiver.label} (Pri: {receiver.priority}, Features: {featureCount})");
                }
                if (group.Count() > 5)
                    sb.AppendLine($"    └─ ... and {group.Count() - 5} more");
            }

            Log.console(sb.ToString());
        }

        private class VisualizationNode
        {
            public string displayName;
            public List<VisualizationNode> children;
            public DiscoveryNode node;
            public List<ReceiverBinding> attachedReceivers;

            public VisualizationNode()
            {
                this.children = new List<VisualizationNode>();
                this.attachedReceivers = new List<ReceiverBinding>();
            }
        }

        private VisualizationNode BuildVisualizationTree(DiscoveryNode discoveryNode)
        {
            var node = new VisualizationNode
            {
                node = discoveryNode,
                displayName = this.FormatNodeDisplay(discoveryNode),
                attachedReceivers = this.allReceivers
                    .Where(x => x.treeNode == discoveryNode && x.receiver is IFeatureContainer && x.parentContainer == null)
                    .OrderBy(x => x.priority)
                    .ToList()
            };

            foreach (var fcBinding in node.attachedReceivers.ToList())
                AddNestedContainerChildren(fcBinding, node);

            foreach (var childNode in discoveryNode.children.OrderByDescending(x => x.priority))
                node.children.Add(this.BuildVisualizationTree(childNode));

            return node;
        }

        private void AddNestedContainerChildren(ReceiverBinding parentBinding, VisualizationNode parentNode)
        {
            var nestedBindings = this.allReceivers
                .Where(x => x.parentContainer == parentBinding.receiver && x.receiver is IFeatureContainer)
                .OrderBy(x => x.priority)
                .ToList();

            foreach (var nestedBinding in nestedBindings)
            {
                parentNode.attachedReceivers.Add(nestedBinding);
                AddNestedContainerChildren(nestedBinding, parentNode);
            }
        }

        private string FormatNodeDisplay(DiscoveryNode node)
        {
            var sb = new StringBuilder();

            if (node.model != null)
            {
                var modelType = node.model.GetType().Name;
                var policy = !node.model.policy.isEmpty ? node.model.policy.ToString() : "∅";
                sb.Append($"[MODEL] {modelType} | Priority: {node.priority} | Policy: {policy}");

                if (node.model.feeds != 0)
                    sb.Append($" | Feeds: {node.model.feeds}");
            }

            return sb.ToString();
        }

        private void PrintVisualizationNode(VisualizationNode node, StringBuilder sb, string prefix)
        {
            sb.AppendLine(prefix + "├─ " + node.displayName);

            var directReceivers = node.attachedReceivers
                .Where(x => x.parentContainer == null)
                .OrderBy(x => x.priority)
                .ToList();

            for (int i = 0; i < directReceivers.Count; i++)
            {
                var receiver = directReceivers[i];
                var isLast = (i == directReceivers.Count - 1) && node.children.Count == 0;
                var bracket = isLast ? "└─" : "├─";
                var receiverType = receiver.receiver?.GetType().Name ?? "Unknown";
                var featureCount = receiver.featureGetters?.Length ?? 0;
                var featureInfo = featureCount > 0 ? $" | Features: {featureCount}" : "";

                sb.AppendLine(prefix + "│  " + bracket + " [FEATURE] " + receiverType + featureInfo + $" (Pri: {receiver.priority})");

                PrintNestedContainers(receiver, sb, prefix + "│     ");
            }

            for (int i = 0; i < node.children.Count; i++)
            {
                var isLast = (i == node.children.Count - 1);
                var childPrefix = prefix + (isLast ? "   " : "│  ");
                this.PrintVisualizationNode(node.children[i], sb, childPrefix);
            }
        }

        private void PrintNestedContainers(ReceiverBinding parentBinding, StringBuilder sb, string prefix)
        {
            var nestedBindings = this.allReceivers
                .Where(x => x.parentContainer == parentBinding.receiver)
                .OrderBy(x => x.priority)
                .ToList();

            for (int i = 0; i < nestedBindings.Count; i++)
            {
                var nested = nestedBindings[i];
                var isLast = (i == nestedBindings.Count - 1);
                var bracket = isLast ? "└─" : "├─";
                var receiverType = nested.receiver?.GetType().Name ?? "Unknown";
                var featureCount = nested.featureGetters?.Length ?? 0;
                var featureInfo = featureCount > 0 ? $" | Features: {featureCount}" : "";

                sb.AppendLine(prefix + bracket + " [FEATURE] " + receiverType + featureInfo + $" (Pri: {nested.priority})");

                PrintNestedContainers(nested, sb, prefix + (isLast ? "   " : "│  "));
            }
        }
    }
}