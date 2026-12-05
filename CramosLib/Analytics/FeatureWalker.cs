using Dapper.Contrib.Extensions;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{/*
    public class FeatureWalker : IEnumerable<AssetFeatures>, IEnumerator<AssetFeatures>
    {
        public AssetFeatures features;

        DateTimeOffset? start;
        DateTimeOffset? stop;
        int pointer;

        public FeatureWalker(AssetFeatures pFeatures, DateTimeOffset? pStart, DateTimeOffset? pStop)
        {
            this.features = pFeatures;
            this.start = pStart;
            this.stop = pStop;
            pointer = -1;
        }

        public AssetFeatures Current => this.features[pointer];

        object IEnumerator.Current => this.features[pointer];

        public void Dispose()
        {
            
        }

        public IEnumerator<AssetFeatures> GetEnumerator()
        {
            return this;
        }

        public bool MoveNext()
        {
            this.pointer++;
            return true;
        }

        public void Reset()
        {
            pointer= -1;
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return this;
        }
    }*/
}
