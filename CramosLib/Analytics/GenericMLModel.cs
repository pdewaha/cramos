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
using static Cramos.Trainer;
using SharpLearning.Containers;

namespace Cramos
{
    abstract public class GenericMLModel : MLModel
    {
        public bool HISTOGRAMIZE = false;

        private IPrediction genericPredictor;

        //        private IPredictorModel<double> predictor;

        // public virtual double[] parametrized(Params pParms) => new double[0];

        private Histogram histogram;
        private int datapoints;
        private long? start, stop;



        [Var(signature =false)]
        public double certainty { get; set; } = 0.5;

        public GenericMLModel(string pSymbols = null) : base(pSymbols)
        {
            this.histogram = new Histogram();
        }

        public IPrediction getPredictor(Asset pA) => this.genericPredictor;

        public override bool loadModels()
        {            
            var result = ModelPackage.findFor(this);

            if (result == null)
                throw new Exception("Couldn't find/load prediction model for (" + this.GetType().Name + ")");

            Log.info("ML", "Loaded ML model (" + result.model + ":" + result.predictormodel + ") with accuracy (" + result.accuracy.Percent(2) + ")");

            this.genericPredictor = ModelPackageIO.load(result.id, result.model);

            if (genericPredictor == null)
                throw new Exception("Couldn't autoload predictor model (" + result.predictormodel + ")");

            return true;
        }

        protected override IPrediction.Prediction? score(Asset pA, EXU pX, double[] pFeatures)
        {
            if (this.inTrainingMode)
                return null;

            var score = this.getPredictor(pA).score(pFeatures);

            if (HISTOGRAMIZE)
                this.profile(pA, pX, score);

            return score;
            //return (this.certainty <= score.certainty) ? score : null;
        }

        private void profile(Asset pA, EXU pX, IPrediction.Prediction prediction)
        {
            this.histogram.push(prediction.prediction);
            datapoints++;

            if (start.HasValue == false)
                start = pX.clientTS;

            stop = pX.clientTS;

        }

        public override void init()
        {
            base.init();
        }

        public override void close()
        {

            if (HISTOGRAMIZE == false)
            {
                Log.info("HISTO", "Profiling disabled on (" + this.GetType().Name+")");
                return;
            }

            Log.info("HISTO", "Profile Model (" + this.GetType().Name + ") generated (" + datapoints + ") predictions from ("+start.Value.FromNanos()+") to ("+stop.Value+")");

            Log.info("HISTO", "Histogramm Prediction distribution on (" + this.GetType().Name + ")");
            this.histogram.showDistributionGraph();
            
            base.close();
        }
        /*
        public override Model clone()
        {
            var model = this.clone() as GenericMLModel;

            model.modelPackage = this.modelPackage;
            return model;
        }
        */

    }
}
