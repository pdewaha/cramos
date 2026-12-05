
using Cramos;
using CryptoExchange.Net;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos 
{
    public interface ILabelEngine
    {

  
        public void Classify(Func<double, long, bool> pProgressCallback);
        public double getFitness();
        public Histogram labelAnalysis { get; set; }
        public Histogram distanceAnalysis { get; set; }
        public void setFeatureDataset(FeatureDataSet pDS);
        
            /*     public List<string> getDimensions();

                 public string getVarSignature(bool pOnlyModified = false);*/
        }

    /***
     * 
     * Takes a FeatureModel and enriches it with labels for supervised learning or performance evaluation
     **/

    public abstract class LabelEngine : ILabelEngine
    {      

        public static string TAG = typeof(LabelEngine).Name;

        public Histogram labelAnalysis { get; set; }
        public Histogram distanceAnalysis { get; set; }

        protected Cramos cramos => Cramos.get();
     //   protected double exchangeOrderDelay;
        protected Params parameters => this.model.parms;
        //protected FeatureDataSet dataset => this.model.dataset;
        
        public TimeFilter filter;
        public long datapoints;

        public double getFitness() => 1d;

        [Var]
        protected double maxTimeFrame;
        [Var]
        protected double minGain;
        [Var]
        protected double maxDrawDown;
        [Var]
        protected double labelsPerHour;

        protected IFeatureModel model;
        protected IFeatureDataSet ds;
        public LabelEngine()
        {
            this.labelAnalysis = new Histogram();
            this.distanceAnalysis = new Histogram();

        }
        public LabelEngine(IFeatureModel pModel)
        {
            try
            {
                this.labelAnalysis = new Histogram();
                this.distanceAnalysis = new Histogram();
                this.model = pModel;

                //                exchangeOrderDelay = this.parameters.simlatency.Length > 0 ? this.parameters.simlatency.FirstOrDefault() : Settings.ORDER_EXECUTION_DURATION;
                filter = new TimeFilter(4 * this.labelsPerHour);

                // Log.info("LABEL", "Labeler resulted in (@@@ " + result.Count() + " @@@) labels for asset (" + pAsset.fqsymbol + ")");
            }
            catch (Exception e)
            {
                Log.error("LABELLER", "Exception during labelling (" + e.Message + ")", e);
            }
 
        }
         
        public void setFeatureDataset(FeatureDataSet pDS) {            
            this.ds = pDS;
        }
        /*
        virtual public List<string> getDimensions()
        {
            return base.getVariables(false).Select(x => x.name).ToList();
        }*/

        protected void noteLabel(ref DataPoint pDP)
        {
            this.labelAnalysis.push(pDP.label.label);
            this.distanceAnalysis.push(pDP.label.duration);
        }

        abstract public void Classify(Func<double, long, bool> pProgressCallback);

    }
}
