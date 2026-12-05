using Microsoft.ML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using static Slapper.AutoMapper;
using System.Xml.Linq;
using Tensorflow.Contrib.Train;
using SharpLearning.Common.Interfaces;

namespace Cramos
{
    abstract public class PinnedMLModel : GenericMLModel
    {
 
        //public Dictionary<long, ModelPackage> classifiers;
       
        public PinnedMLModel(string pSymbols = null) : base(pSymbols)
        {
        //    this.classifiers = new Dictionary<long, ModelPackage>();
        }

        public override bool loadModels()
        {

            // base.loadModels();
            /*
            foreach (var asset in Cramos.get().getAssets().getUsingPolicy(this.policy).getSelected())
            {
                var model = ModelPackage.load(this, asset, this.parametrized(this.parms));

                if (model == null)
                    throw new Exception("Couldn't load model for (" + asset.fqsymbol + ") for class (" + this.GetType().Name + ")");

                this.classifiers.Add(asset.id, model);
            }*/

            return true;
        } 
        /*
        protected override IPrediction.Prediction? score(Asset pA, EXU pX, double[] pFeatures)
        {
            if (this.inTrainingMode)
                return null;

            if (this.classifiers.ContainsKey(pA.id) == false)
                throw new Exception("No model loaded for (" + this.GetType().Name + ") and asset (" + pA.fqsymbol + ")");

            var model = this.classifiers[pA.id];

            var result = model.trainer.predict(pFeatures);

            return result;
        }
        */

        /*
        public override Model clone()
        {
            var model = this.clone() as PinnedMLModel;

            model.classifiers = this.classifiers;
            return model;
        }
        */

    }
}
