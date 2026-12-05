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
using static TorchSharp.torch.utils;

namespace Cramos
{
    public class FabricSim 
    {
        public const int ML_ITERATIONS = 1;

        private MLModel model;
        private Fabric fabric;
        private Fabric.Pad pad;
        private ModelFeeder feeder;
        private DateTimeOffset? started;

        public FabricSim(Fabric pF)
        {
            this.fabric = pF;
            this.feeder= new ModelFeeder(this.fabric);
            //this.lamp = new MLLamp(, 30);
        }

        public bool isAllowed(Fabric.Pad P) => P.parms.ml && Utils.isSubClass<ISimulatable>(P.parms.model) && P.parms.validateonly==false && P.parms.learnonly==false;


        public void feedProgress()
        {
            if (this.started.HasValue == false)
                return;

            var dataSet = this.pad.dataset.datapoints;
    
            ExchangeSimulator.instance.restore();

            for (int i = 0; i < dataSet.Count; i++)
                ExchangeSimulator.instance.digest(ref dataSet[i]);

            ExchangeSimulator.instance.backup();
            dataSet.Clear();
        }



        public bool start(Fabric.Pad pPad)
        {
            try
            {
                this.started = Cramos.RealNow();
                this.pad = pPad;
                this.model = pPad.model as MLModel; 
                this.model.inTrainingMode = false;

                if (pPad.parms.logbook)
                    LogBook.Enable();

                if (this.model is ISimulatable == false)
                {
                    Log.info("ML", "Model (" + pPad.model.GetType().Name + ") does not support simulation");
                    return false;
                } 

                using (var c = crono.start("Learning"))
                {

                    if (this.model.loadModels() == false)
                        throw new Exception("Couldn't autoload models for predictions");

                    var predictor = (model as GenericMLModel).getPredictor(null);
//                    new MLAnalytics(pPad, predictor, null).calculateDatasetPredictions();

//                    Log.info("ML", "Not creating ML Reports, as labelling is disabled");

                    calculateSimulation();

                    this.fabric.notifyProgress(1d);

                    this.analyze(pPad);                     
                }
                    
                //      Log.info("ML", "Finished experiment with result (" + trainer.GetType().Name + ") with error (" + trainer.testError + ")");

            }
            catch (Exception ex)
            {
                Log.error("ML", "Error during SIM routines (" + ex.Message + ")", ex);
                return false;
            }

            return true;
        }

        private void calculateSimulation()
        {    

            using (var c = crono.start("MLSIMULATOR"))
            {
                Log.info("MLSIM", "Started Machine Learning Simulation on (" + model.GetType().Name + ")");


                if (this.feeder.start(this.pad) == null)
                    throw new Exception("Couldn't execute simulation on Fabric in run (" + Cramos.get().getRunID() + ")");

                //this.fabric.runrun = (long)c.getRuntime().TotalSeconds;
            }


            Log.info("FabricSim", "FabricSim done spooling");

            ExchangeSimulator.instance.wrapup();

            var r = ExchangeSimulator.instance.report;

            r.log("Synthesis report");

            this.pad.probe.netpnl = (double) r.netpnl;
            this.pad.probe.fees = (double) r.fees;
            this.pad.probe.pnl = (double) r.pnl;
            this.pad.probe.wins = (int) r.takeprofits;
            this.pad.probe.losses = (int) r.stoplosses;
            this.pad.probe.positions = r.positions;

            this.pad.probe.calculateSimulationKPI();
            this.pad.probe.buildConclusion();

            this.pad.probe.save();

            if (this.pad.package != null && this.pad.probe.netpnl < 0)
            {
                Log.info("FabricSIM", "NetPnl negative for package ("+this.pad.package.id+"), deleting model)");
                ModelPackageIO.delete(this.pad.package.id);

            }
        }

        private Trainer spawn(Type pType, F64Matrix pFeatures, double[] pLabels, string[] pFeatureNames)
        {
            return Activator.CreateInstance(pType,  pFeatures, pLabels, pFeatureNames) as Trainer;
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
