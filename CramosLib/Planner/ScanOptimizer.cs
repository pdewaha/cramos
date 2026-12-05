using Cramos.Framework.Pipeline;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SharpLearning.Optimization;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Keras.Engine;
using static Microsoft.FSharp.Core.ByRefKinds;

namespace Cramos
{
    public class ScanOptimizer
    {
        private Params reference;
        private Model model;
        private OrderedDictionary<string, IParameterSpec> dynamics;
        private Dictionary<string, double> statics;
        private Func<Dictionary<string, double>, double[], OptimizerResult> runner;
        public long totalExpectedCalls;

        public ScanOptimizer(Params pParms)
        {
            this.reference = pParms;
            this.model = Utils.getInstance<Model>(pParms.model);
            this.dynamics = new OrderedDictionary<string, IParameterSpec>();
            this.statics = new Dictionary<string, double>();

            (this.statics, this.dynamics) = evalParameters(this.model, this.reference);
        }

        public bool isNonce => this.dynamics.Count() == 0;
        public Dictionary<string, double> getStaticVariables() => this.statics;

        public bool run(Func<Dictionary<string, double>, double[], OptimizerResult> pRunner, int pWorkers, int pIterations, bool pOptimize)
        {
            this.runner = pRunner;

            var variables = this.dynamics.GetOrderedItems().Select(x => x.Value).ToArray();
            var workers = (int)(pWorkers < 2 ? 1 : pWorkers);

            OptimizerResult result;

            if (pOptimize)
            {
                var randomSearchPointCount = Settings.RANDOMSEARCH_OPTIMIZATION_COUNT;
                var randomStartPointCount = (int) Math.Max(this.reference.startpoints, this.dynamics.Count() * 4);

                this.totalExpectedCalls = randomStartPointCount + (pIterations*workers);

                Log.info("OPTIMIZER", "Expected space size ("+totalExpectedCalls+") for bayesian optimizer with ("+randomStartPointCount+") startpoints");

                var bayes = new BayesianOptimizer(variables, pIterations, (int) randomStartPointCount, workers, randomSearchPointCount, 42, pWorkers > 1, workers);
                result = bayes.OptimizeBest(this.launch);
            } else
            {

                int steps = Settings.DEFAULT_MIN_MAX_GRID_STEPS;

                variables = variables.Select(x=>x is MinMaxParameterSpec ? new GridParameterSpec(Utils.GenerateInterpolatedValues((x as MinMaxParameterSpec).Min, (x as MinMaxParameterSpec).Max, steps)) : x).ToArray();

                var gsearch = new GridSearchOptimizer(variables, pWorkers > 1, workers);
                result = gsearch.OptimizeBest(this.launch);
            }

            Log.info("OPTIMIZER", "%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%");
            Log.file("scans", "Received results for scan with best [" + result.Error + "] probes and parms ("+ string.Join(',', this.merge(result.ParameterSet)) + ")");
            Log.info("OPTIMIZER", "%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%");

            /*
            Log.info("OPTIMIZER", "%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%");
            Log.file("scans", "Received results for scan with ["+result.Count()+"] probes");

            int i = 0;
            foreach (var item in result.OrderBy(x => x.Error))            
                Log.file("scans", i++ + ": " + item.Error + "\t " +string.Join(',', this.merge(item.ParameterSet)));
            
            Log.info("OPTIMIZER", "%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%%");
            */

            return true;
        }

        private Dictionary<string, double> merge(double[] x)
        {
            var parms = statics.ToDictionary(entry => entry.Key, entry => entry.Value);

            int i = 0;
            foreach (var item in this.dynamics.GetOrderedItems())
                parms.Add(item.Key, x[i++]);

            return parms;
        }

        private OptimizerResult launch(double[] x) => this.runner(this.merge(x), x);

        public static (Dictionary<string, double> statics, OrderedDictionary<string, IParameterSpec> dynamics) evalParameters(Model pModel, Params pParms)
        {

            var dynamics = new OrderedDictionary<string, IParameterSpec>();
            var statics = new Dictionary<string, double>();       
            var variables = pParms.Variables; //.getExpression();

            var stages = new List<Fabric.STAGE>() { Fabric.STAGE.FEATUREBUILDER, Fabric.STAGE.LABELING, Fabric.STAGE.ML };

            if (pParms.validateonly == false && pParms.learnonly == false)
                stages.Add(Fabric.STAGE.SIMULATION);

            if (pParms.simonly)
                stages = new List<Fabric.STAGE>() { Fabric.STAGE.SIMULATION };

            Log.info("SCAN", "Chose stages for optimized scanning (" + string.Join(",", stages) + ")");

            foreach (var variable in pModel.getDimensions(stages.ToArray()))
            {
                var expression = variables.getStringExpression(variable);
                if (expression == null)
                    continue;

                if (expression.isScalar)
                    statics.Add(variable, (double)expression.getScalar());
                else
                    dynamics.Add(variable, expression.toParameterSpec());
            }

            foreach (var variable in pModel.getDimensions(Fabric.STAGE.FEATUREBUILDER, Fabric.STAGE.LABELING, Fabric.STAGE.ML, Fabric.STAGE.SIMULATION))
            {
                var expression = variables.getStringExpression(variable);
                if (expression == null || statics.ContainsKey(variable))
                    continue;

                if (expression.isScalar)
                    statics.Add(variable, (double)expression.getScalar());

            }

            return (statics, dynamics);
        }
         
    }
}
