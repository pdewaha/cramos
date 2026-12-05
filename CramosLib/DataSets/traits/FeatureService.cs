using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Cramos
{
    /// <summary>
    /// Marks a property as a compilable feature for ML pipelines.
    /// Used by FeatureHelper to discover properties that should be included in the feature vector.
    /// </summary>
    public class FeatureAttribute : Attribute
    {
        public string prefix;
        public string label;
        public bool hidden;
    }

    /// <summary>
    /// Represents a discovered feature entry with its getter function.
    /// </summary>
    public class FeatureServiceEntry
    {
        public int depth;
        public bool hidden;
        public string name;
        public Func<double> simpleGetter;
        public IFeatureContainer container;
        public IFeatureContainer.IFeedFunction func;
    }

    public interface IFeatureService
    {
        double[] features { get; set; }
        string[] names { get; set; }
    
    }
     
}