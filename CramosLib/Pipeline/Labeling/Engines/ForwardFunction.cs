using Cramos.Commands;
using Microsoft.ML.Trainers.FastTree;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class ForwardFunction : LabelEngine
    {
        private Dictionary<long, Asset> directory;

        protected dpSetEvaluator setEvaluator;
        public delegate float dpSetEvaluator(Asset pAsset, ref DataPoint pCurrent, ScalableStructureRunner pSet);

        private Action initCallback;

        public ForwardFunction() : base()
        {

        }

        public ForwardFunction(IFeatureModel pModel, dpSetEvaluator pSetEvaluator, Action pInit = null) : base(pModel)
        {
            this.setEvaluator = pSetEvaluator;
            this.initCallback = pInit;
        }


        public override void Classify(Func<double, long, bool> pProgressCallback)
        {
            long[] assets = null;

            var ds = (this.ds as FeatureDataSet);
            var firstAsset = this.ds[0].asset;
            var runner = new ScalableStructureRunner(ds.datapoints, firstAsset, true);

            this.directory = new Dictionary<long, Asset>();
            this.directory.Add(firstAsset, Cramos.get().getAsset(firstAsset));

            int k = 0;

            do
            {
                if (this.initCallback != null)
                    this.initCallback();

                var focusedAsset = this.directory[this.directory.Keys.First()];

                for (long i = 0; i < this.ds.Count; i++)
                {
                    if (ds[i].asset != focusedAsset.id)
                        continue;

                    ds[i].label.label = (float) this.setEvaluator(focusedAsset, ref ds[i], runner.StartFrom(i + 1));

                    if (double.IsNaN(ds[i].label.label) == false)
                    {                    
                       // this.noteLabel(ref ds[i].label);
                    }

                    k++;

                 //   Log.console("LABEL ["+i+"] =  " + this.dataset.data[i].label);
                    
                    if (i % 50000 == 0)
                        pProgressCallback((double)k/(double)this.ds.Count, k);
                }

                this.directory.Remove(focusedAsset.id);

                if (focusedAsset.id == firstAsset)
                {
                    foreach (var assetid in runner.getIdenfitiedAssets())
                    {
                        if (assetid != firstAsset)
                        {
                            this.directory.Add(assetid, Cramos.get().getAsset(assetid));
                        }
                    }
                }
 
            } while (this.directory.Count() > 0);

            
       
        }

    }
}
