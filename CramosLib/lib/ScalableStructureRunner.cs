using MathNet.Numerics.Financial;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.ML;
using Microsoft.ML.AutoML;
using Microsoft.ML.Data;
using SharpLearning.Containers.Matrices;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using static TorchSharp.torch.utils;

namespace Cramos
{
    public class ScalableStructureRunner 
    {

        public long offset;
        private ScalableStructure<DataPoint> set;
        private long? assetUnderFocus;
        private Dictionary<long, long> assetsFound;
        private bool enumerateAssets;
        private long startPoint;


        public ScalableStructureRunner(ScalableStructure<DataPoint> pSet, long? assetUnderFocus, bool pEnumerateAssets=true) : base()
        {
            this.assetsFound = new Dictionary<long, long>();
            this.enumerateAssets = pEnumerateAssets;
            this.set = pSet;
            this.assetUnderFocus = assetUnderFocus;
            this.startPoint = 0;
        }
  

        public bool MoveNext()
        {
            while (++this.offset < this.set.Count && (this.assetUnderFocus.HasValue && this.set[offset].asset != this.assetUnderFocus.Value))
            {
           //     Log.console("Skipping");
                this.checkAssetEnumeration();              
            }

            if (this.offset<this.set.Count) 
            {
                this.checkAssetEnumeration();
         //       Log.console("Movement finished at "+this.offset);
                return true;
            }

            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void checkAssetEnumeration()
        {
            if (this.enumerateAssets)
            {
                if (this.enumerateAssets && this.assetsFound.ContainsKey(this.set[this.offset].asset) == false)
                {
                    this.assetsFound.Add(this.set[this.offset].asset, 1);
                }
                /*                else
                                    this.assetsFound[this.set[this.offset].asset]++;*/
            }
        }

        public ScalableStructureRunner StartFrom(long pIndex)
        {
            this.startPoint = pIndex-1;
            this.offset = pIndex-1;
            return this;
        }
         
        public ScalableStructureRunner GetEnumerator()
        {
            this.offset = this.startPoint;
            return this;
        }

        public long[] getIdenfitiedAssets() => this.assetsFound.Keys.ToArray();
        public ref DataPoint Current => ref this.set[this.offset];
    }
}
