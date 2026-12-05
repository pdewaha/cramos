using Dapper.Contrib.Extensions;
using Microsoft.ML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Job
    {
        public long id;
        public long fabricid;
        public long runid;
        public Asset asset;
        public Params parameters;
        public Fabric.STAGE stage;
   //     public LabelSet labels;
        //public StrategyLogic strategy;
        public SynthesisReport report;        
        public double fitness;
        public ModelPackage model;
        public double runtime;
        public Counters counters;
        public bool killed;
        public FeatureDataSet dataset;
        public string signature;

  //      public Dictionary<Pipeline.STAGE, Dictionary<string, double>> delta;
        public Job()
        {
            this.id = Cramos.getID();
            this.model = new ModelPackage();
            this.counters = Counters.get();
         //   this.delta = new Dictionary<Pipeline.STAGE, Dictionary<string, double>>();
        }
        
        public Job clone(Fabric.STAGE pStage/*, Params pParams = null*/)
        {

            this.parameters = this.parameters.cloneAndMerge();
            //this.delta = this.delta.ToDictionary(x => x.Key, x => x.Value.ToDictionary(x => x.Key, x => x.Value));

            //      var newStrat = StrategyLogic.spawn(this.strategy.parameters.cloneAndMerge(pParams), this.asset);
            /*var newStrat = (Strategy) Activator.CreateInstance(this.strategy.GetType(), );

            if (this.asset != null)
                newStrat.setAsset(this.asset);

            newStrat.allocate();

            */

            if (pStage == Fabric.STAGE.SIMULATION)
            {
               // newStrat.models =  this.strategy.models;
            } else
            {
                var halt = true;
            }

            //var newFeatures = this.dataset != null ? this.dataset.clone() : null;

            var result = new Job()
            {
                id = Cramos.getID(),
                runid = this.runid,
                fabricid = this.fabricid,
                //labels = (pStage != Pipeline.STAGE.LABELING) ? this.labels : null,
                report = (pStage != Fabric.STAGE.SIMULATION) ? this.report : null,
                stage = this.stage,
                runtime = this.runtime,
                model = (pStage == Fabric.STAGE.SIMULATION) ? this.model : new ModelPackage(),
                counters = this.counters.clone(),
                parameters = this.parameters,
              //  delta = this.delta.ToDictionary(x => x.Key, x => x.Value.ToDictionary(x => x.Key, x => x.Value)),
              //  dataset = newFeatures, FXTODO
            };
          
            return result;
        }
    }
}
