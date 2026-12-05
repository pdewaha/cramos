using Newtonsoft.Json;
using Cramos.Framework.Pipeline;
using CryptoExchange.Net;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.ML;
using Microsoft.ML.AutoML;
using Microsoft.ML.Data;
using NumSharp.Utilities;
using SharpLearning.Containers.Matrices;
using SharpLearning.GradientBoost.Learners;
using SharpLearning.GradientBoost.Models;
using SharpLearning.Optimization;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Contexts;
using static Cramos.Features;
using static TorchSharp.torch.distributions.transforms;
using SharpLearning.DecisionTrees.Models;
using SharpLearning.RandomForest.Models;
using SharpLearning.InputOutput.Serialization;
using SharpLearning.Common.Interfaces;
using System.IO.Compression;
using TorchSharp.Utils;
using CsvHelper;
using Plotly.NET;
using System.IO;
using Newtonsoft.Json.Linq;
using static System.Net.WebRequestMethods;
using Microsoft.ML.Tokenizers;

namespace Cramos
{
    public class ML
    {
        public const int ML_ITERATIONS = 1;

        private MLLamp lamp;
        private MLModel model;
        private Fabric fabric;


        public ML(Fabric pF)
        {
            this.fabric = pF;

            //this.lamp = new MLLamp(, 30);
        }

        public bool isAllowed(Fabric.Pad P) => P.parms.ml && Utils.isSubClass<MLModel>(P.parms.model) && P.parms.simonly == false;

        /*
        private void scanProgress(double pProgress, double pError, Fabric.Pad pPad)
        {
         //   Log.debug("ML", "Scan progress (" + pProgress.Percent() + ") with error now (" + pError + ")");

            Log.debug("LABELS", "ML progress to (" + pPad.probe.coverage.Percent(1) + ") for id ("+pPad.id+")");

            this.fabric.notifyProgress(pProgress);

            pPad.probe.coverage = Math.Min(1, 2d/3d+ (pProgress/3d));
            pPad.probe.save();

            //this.analyze(pPad);

            /*if (this.scan.breakIterations)
                throw new Exception("Unpromissing ml stage, breaking");*/
        /*}
        */


        public bool start(Fabric.Pad pPad)
        {
            try
            {
                this.model = pPad.model as MLModel;

                using (var c = crono.start("Learning"))
                {
                    Log.info("LABELING", "Started Machine Learning on (" + model.GetType().Name + ") over dataset size (" + (model.dataset?.Count ?? 0) + ") and (" + model.dataset.names.Count() + ") features");


                    if (pPad.parms.validateonly == false)
                    {
                        //var split = new MLDataSet(model.dataset).split();

                        var mldataset = new MLDataSet(model.dataset, model.dataset.names, this.model is MLClassificationModel ? (this.model as MLClassificationModel).CLASSES : null);

                        pPad.probe.splitmode = pPad.parms.getSplitMethod().ToString();

                        (pPad.trainset, pPad.testset) = mldataset.split(Settings.ML_LIB_TRAINING_PERCENTAGE, pPad.parms.getSplitMethod());

                        Log.info("ML", "Split whole dataset of (" + mldataset.Count + ") to training (" + pPad.trainset.Count + ") and testing (" + pPad.testset.Count + ") using mode (" + pPad.parms.getSplitMethod() + ") on upper level split");

                        pPad.trainer = model.trainer;

                        var trainer = this.spawn(model.trainer, pPad.trainset);

                        pPad.probe.validationsize = pPad.testset.Count;

                        trainer.prepare(this.model);

                        var probe = trainer.scan(ML_ITERATIONS, (a, b) => this.fabric.notifyProgress(a, 0));
                        if (probe == null)
                            throw new Exception("ML training failed");

                        trainer.start(probe.ParameterSet);

                        new MLAnalytics(pPad, trainer.getWrappedPredictor(), trainer).process();
                        new MLReport(pPad).show(c, trainer.getWrappedPredictor(), trainer);

                        pPad.package = ModelPackage.build(pPad, trainer);

                        pPad.package.save();

                        if (pPad.package.accuracy > Settings.MIN_ACCURACY_FOR_SAVING)
                        {
                            using (var cr = crono.start("SAVING ML"))
                            {

                                var serializablePredictor = trainer.getSerializablePredictor();

                                Log.info("ML", "Saving Predictor (" + trainer.GetType().Name + ")");

                                ModelPackageIO.save(pPad.package.id, serializablePredictor);
                                ModelPackageIO.clean();

                                Log.info("ML", "Saving took (" + cr.getPrettyRuntime() + ")");
                            }
                        }

                    }
                    else
                    {
                        Log.info("ML", "Doing ML prediction validation run");

                        if (model is GenericMLModel == false)
                            throw new Exception("Only GenericMLModels are supported for validation");

                        if (model.loadModels() == false)
                            throw new Exception("Couldn't autoload models for predictions");

                        var predictor = (model as GenericMLModel).getPredictor(null);

                        new MLAnalytics(pPad, predictor, null).process();
                        new MLReport(pPad).show(c, predictor, null);
                    }


                    this.fabric.notifyProgress(1d, 0);

                    this.analyze(pPad);

                    //   model.close();

                    if (pPad.parms.output != null)
                        (new FeatureWriter()).writeInventory(pPad);
                }

            }
            finally
            {
                if (pPad.parms.validateonly==false && pPad.parms.output != null)
                    (new FeatureWriter()).writeInventory(pPad);
            }
                //      Log.info("ML", "Finished experiment with result (" + trainer.GetType().Name + ") with error (" + trainer.testError + ")");
                 

            return true;
        }

        private Trainer spawn(Type pType, IFeatureDataSet pDS)
        {
            return Activator.CreateInstance(pType, pDS) as Trainer;
        }




        public void analyze(Fabric.Pad pPad)
        {
            /*
            var result = this.lamp.evaluate(pPad, this.scan.progress);

            if (this.scan.progress < 1 && result.opinion == LampLight.OPINION.BREAK)
            {
                Log.info("ML", "Breaking current ML as lamplight thinks it is useless");
                this.scan.stopOperations();
            }*/
        }

        public string[] getDimensions(Params pP)
        {
            return new string[0];
        }
    }
}
