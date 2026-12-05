using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Cramos
{
    /// <summary>
    /// Lightweight model registry for accessing discovered models by hash or label
    /// Decoupled from discovery - models can be discovered without registration
    /// </summary>
    public class ModelRegistry
    {
        private Dictionary<int, Model> modelsByHash;
        private Dictionary<string, Model> modelsByLabel;
        private List<Model> allModels;

        public ModelRegistry()
        {
            this.modelsByHash = new Dictionary<int, Model>();
            this.modelsByLabel = new Dictionary<string, Model>();
            this.allModels = new List<Model>();
        }

        /// <summary>
        /// Register a discovered model for later access
        /// </summary>
        public void RegisterModel(string pLabel, Model pModel)
        {
            if (pModel == null)
                return;

            int hash = pModel.hash();

            if (!this.modelsByHash.ContainsKey(hash))
            {
                this.modelsByHash[hash] = pModel;
                this.modelsByLabel[pLabel] = pModel;
                this.allModels.Add(pModel);

                Log.debug("ModelRegistry", $"Registered model: {pLabel} (Hash: {hash})");
            }
        }

        /// <summary>
        /// Get a model by its hash (useful for identifying duplicate models)
        /// </summary>
        public Model GetModelByHash(int pHash)
        {
            return this.modelsByHash.TryGetValue(pHash, out var model) ? model : null;
        }

        /// <summary>
        /// Get a model by its hierarchical label (e.g., "First_model_sma_wma")
        /// </summary>
        public Model GetModelByLabel(string pLabel)
        {
            return this.modelsByLabel.TryGetValue(pLabel, out var model) ? model : null;
        }

        /// <summary>
        /// Get all registered models
        /// </summary>
        public List<Model> GetAllModels() => new List<Model>(this.allModels);

        /// <summary>
        /// Get models of a specific type (e.g., MLClassificationModel)
        /// </summary>
        public List<T> GetModelsOfType<T>() where T : Model
        {
            return this.allModels.OfType<T>().ToList();
        }

        /// <summary>
        /// Get models matching a pattern (for batch hyperparameter setting)
        /// </summary>
        public List<Model> GetModelsByLabelPattern(string pPattern)
        {
            return this.modelsByLabel
                .Where(x => x.Key.Contains(pPattern))
                .Select(x => x.Value)
                .ToList();
        }

        /// <summary>
        /// Clear the registry
        /// </summary>
        public void Clear()
        {
            this.modelsByHash.Clear();
            this.modelsByLabel.Clear();
            this.allModels.Clear();
            Log.debug("ModelRegistry", "Registry cleared");
        }

        /// <summary>
        /// Print all registered models for inspection
        /// </summary>
        public void PrintRegistry()
        {
            var sb = new StringBuilder();
            sb.AppendLine("\n╔════════════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║                       MODEL REGISTRY                                ║");
            sb.AppendLine("╚════════════════════════════════════════════════════════════════════╝\n");

            sb.AppendLine($"Total Models: {this.allModels.Count}\n");

            foreach (var model in this.allModels)
            {
                var labels = this.modelsByLabel.Where(x => x.Value == model).Select(x => x.Key).ToList();
                sb.AppendLine($"Type: {model.GetType().Name}");
                sb.AppendLine($"Hash: {model.hash()}");
                sb.AppendLine($"Labels: {string.Join(", ", labels)}");
                sb.AppendLine($"Policy: {model.policy}");
                sb.AppendLine($"Feeds: {model.feeds}");
                sb.AppendLine();
            }

            Log.console(sb.ToString());
        }
    }
}