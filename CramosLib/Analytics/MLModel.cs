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
using Newtonsoft.Json;
using SharpLearning.Metrics.Classification;

namespace Cramos
{
    abstract public class MLModel : DescriptiveModel<IPrediction.Prediction?>
    {
      
        public abstract int VERSION { get; }
        public abstract Type trainer { get; }

        public bool inTrainingMode;
        public bool exchangeSimulation;

        /* FXTODO
        public double[] features => this.featureService.features;
        */

   //     public ExchangeSimulator ExchangeSimulator;       
        
        public virtual double[] parametrized(Params pParms) => new double[0];

        public MLModel(string pSymbols = null) : base(pSymbols)
        {
        }

        abstract public bool loadModels();
         
        public override void receiveFeed(Asset a, Instrument pI, EXU x)
        {
            base.receiveFeed(a, pI, x);
            /* FXTODO
            if (this.featureService != null && this.inTrainingMode == false) {

                var score = this.score(a, x, this.features);

                if (this.allowFeatureSet)
                {
                    // Not ideal, as dataset last row is written elsewhere, and code flow relies on call order
                    ref DataPoint tmp = ref this.dataset.data.top;
                    tmp.certainty = score?.certainty ?? double.NaN;
                    tmp.prediction = score?.prediction ?? double.NaN;
                }
                    

                this.setEvaluation(score);
            }*/
        }

 

        virtual public double customValidation(FeatureDataSet pDS, double pThreshold=0.5d) => double.NaN;

        public override void init()
        {
            base.init();
        }

        abstract protected IPrediction.Prediction? score(Asset pA, EXU pX, double[] pFeatures);
 
    }
}
