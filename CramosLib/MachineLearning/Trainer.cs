using SharpLearning.CrossValidation.TrainingTestSplitters;
using SharpLearning.Optimization;

namespace Cramos
{
    abstract public class Trainer
    {

        protected IFeatureDataSet mlDataSet;

        protected int iterations;
        protected int totalIterations;

        public TrainingTestSetSplit split;

        public abstract long TestSize { get;  }
        public abstract long TrainSize { get; }

        protected Dictionary<string, int> nameToIndex => this.names.Select((s, index) => new { s, index }).ToDictionary(x => x.s, x => x.index);

        public abstract Dictionary<string, double> getFeatureImportance();

        public abstract OptimizerResult scan(int pIterations, Action<double, double> pProgress);

        protected Action<double, double> progressCallback;

        public double testError;
        public string testDetails;

        protected string[] names;

        protected MLModel mlmodel;

        public Trainer(IFeatureDataSet pMLDataSet)
        {
            this.mlDataSet = pMLDataSet;
            this.names = pMLDataSet.getFeatureNames();
        }

        public Trainer()
        {
        }

        public virtual void prepare(MLModel pMLModel)
        {
            this.mlmodel = pMLModel;
        }

        abstract public IPrediction getWrappedPredictor();
        //abstract public Object getPredictor();
        abstract public Object getSerializablePredictor();

        public bool isClassifer => this.GetType() == typeof(RFClassification) || this.GetType() == typeof(DTClassification) || this.GetType() == typeof(MLNetClassificationTrainer);

        public string getFeatureImportanceAsString() => "[" + String.Join(',', this.getFeatureImportance().Select(x => x.Key + "=" + x.Value)) + "]";
 
        abstract public IPrediction.Prediction predict(ArraySegment<double> p);
         
        abstract public double start(double[] p);
        abstract public string explain(double[] pProp);
     
        protected void incProgress()
        {
            iterations++;

            if (progressCallback != null)
                this.progressCallback((double)iterations / (double)totalIterations, this.testError);

        }

        public virtual void dump()
        {
            Log.console("---------\nML REPORT\n---------");

            Log.console("Training size: ".PadRight(25) + this.split.TrainingSet.Targets.Count());
            Log.console("Testsize: ".PadRight(25) + this.split.TestSet.Targets.Count());
            Log.console("Error: ".PadRight(25) + this.testError);
            Log.console("Details:\n" + (this.testDetails ?? ""));

            Log.console("\nFeature importances");

            var m = new Matrix(16);

            foreach (var item in this.getFeatureImportance())
            {
                m.add(item.Key, item.Value.R(6));
            }
            m.printHorizontal();
        } 
         
    }
}
