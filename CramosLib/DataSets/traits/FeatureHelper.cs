using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Cramos
{
    public static class FeatureHelper
    {
        /// <summary>
        /// Reflects on an object to find [Feature] properties and child IFeatureContainers.
        /// Builds hierarchical names with consistent underscore separators.
        /// Skips Model-type properties (they're discovered separately as child models).
        /// </summary>
        public static List<FeatureServiceEntry> getFeatures(object target, string prefix, int depth, bool hidden)
        {
            var result = new List<FeatureServiceEntry>();

            foreach (var pi in target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var attr = pi.GetCustomAttribute<FeatureAttribute>();

                // Skip if not a [Feature] and not a child container
                if (attr == null && !typeof(IFeatureContainer).IsAssignableFrom(pi.PropertyType))
                    continue;

                // CRITICAL: Skip Model-type properties - they're discovered separately by UnifiedModelDiscovery tree traversal
                // This prevents double-discovery of nested models
                if (typeof(Model).IsAssignableFrom(pi.PropertyType))
                    continue;

                // Build hierarchical name: use underscore as consistent separator
                var entry = new FeatureServiceEntry
                {
                    name = (prefix ?? "") + (attr?.label ?? pi.Name),
                    depth = depth,
                    hidden = hidden || (attr?.hidden ?? false)
                };

                if (pi.PropertyType == typeof(double))
                {
                    var getter = (Func<double>)Delegate.CreateDelegate(typeof(Func<double>), target, pi.GetGetMethod());
                    entry.simpleGetter = getter;  // ← Store simple getter
                    entry.func = (a, i, e) => getter();  // Keep for compatibility
                    result.Add(entry);
                }
                else if (typeof(IFeatureContainer).IsAssignableFrom(pi.PropertyType))
                {
                    // Recursive discovery for nested containers (but NOT Models)
                    if (pi.GetValue(target) is IFeatureContainer child)
                    {
                        // Continue with underscore-separated prefix: prefix + propertyName + "_"
                        result.AddRange(getFeatures(child, entry.name + "_", depth + 1, entry.hidden));
                    }
                }
            }

            return result;
        }

        private static bool isNumber(PropertyInfo pi) => pi.PropertyType == typeof(double);
        private static bool isContainer(PropertyInfo pi) => typeof(IFeatureContainer).IsAssignableFrom(pi.PropertyType);

        private static FeatureServiceEntry? qualify(PropertyInfo pi, string prefix, int pDepth, bool pHidden)
        {
            var attr = pi.GetCustomAttribute<FeatureAttribute>();
            if (attr == null && !isContainer(pi)) return null;

            bool hidden = pHidden || (attr?.hidden ?? false);
            string name = (prefix ?? "") + (attr?.label ?? pi.Name);

            return new FeatureServiceEntry { name = name, depth = pDepth, hidden = hidden };
        }

        private static List<FeatureServiceEntry> handleNumber(object pTarget, PropertyInfo pPI, FeatureServiceEntry entry)
        {
            var getMethod = pPI.GetGetMethod();
            var reflGet = (Func<double>)Delegate.CreateDelegate(typeof(Func<double>), pTarget, getMethod);
            entry.func = (Asset a, Instrument i, EXU e) => reflGet();
            return new List<FeatureServiceEntry>() { entry };
        }

        private static List<FeatureServiceEntry> handleContainer(object pTarget, PropertyInfo pPI, FeatureServiceEntry entry)
        {
            entry.container = pPI.GetValue(pTarget) as IFeatureContainer;
            if (entry.container == null) return null;

            var result = getFeatures(entry.container, entry.name + "_", entry.depth + 1, entry.hidden);
            return result;
        }
    }
}
