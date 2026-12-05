using Cramos.Commands;
using MathNet.Numerics.Statistics;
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
    public class ForwardFunctionWithSequencing<T> : ForwardFunction where T: struct
    {
        [Var]
        public double LabelingVarExample { get; set; } = 0;

        public delegate T dpExtractor<T>(Asset pAsset, ref DataPoint pCurrent, ref DataPoint pRunningDP);
        public delegate float dpSetWSEvaluator(Asset pAsset, ref DataPoint pCurrent, List<T> Set);

        dpExtractor<Nullable<T>> extractor;
        dpSetWSEvaluator evaluator;

        private List<T> workset;

        public ForwardFunctionWithSequencing() : base()
        {

        }

        public ForwardFunctionWithSequencing(IFeatureModel pModel, dpExtractor<Nullable<T>> pExtractor,  dpSetWSEvaluator pSetEvaluator,  Action pInit = null) : base(pModel, null, pInit)
        {
            this.extractor = pExtractor;
            this.evaluator = pSetEvaluator;
            this.setEvaluator = this._evaluator;
            this.workset = new List<T>();
//            this.setVarsFromParams(pModel.parms);
        }

        public float _evaluator(Asset pAsset, ref DataPoint pCurrent,  ScalableStructureRunner pSet)
        {

            var ts = pCurrent.ts;
            int i = 0;

            this.workset.Clear();

            foreach (ref var dp in pSet)
            {
                var tmp = this.extractor(pAsset, ref pCurrent, ref dp);
                if (tmp.HasValue==false)
                {
                    break;
                } 

                this.workset.Add(tmp.Value);
            }

            return this.evaluator(pAsset, ref pCurrent, this.workset);
        }
        /*
        public override void Classify(Func<double, long, bool> pProgressCallback)
        {
            base.Classify(pProgressCallback); 
        }
        */
    }
}
