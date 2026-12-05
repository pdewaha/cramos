using Dapper.Contrib.Extensions;

namespace Cramos.Framework.Pipeline
{
    [Table("probe")]
    public class Probe
    {
        [ExplicitKey]
        public long id { get; set; }
        public long scanid { get; set; }
        public DateTimeOffset? created { get; set; }
        public DateTimeOffset? finished { get; set; }

        public string model { get; set; }
        public Params parameters { get; set; }
        public double coverage { get; set; }
        public long datapoints { get; set; }
        public long labelclasses { get; set; }        
        public long labels { get; set; }
        public double labelstd { get; set; }
        public double labelmean { get; set; }
        public long runtime { get; set; }


        public string trainer { get; set; }
        public string splitmode { get; set; }

        public long trainsize { get; set; }
        public long testsize { get; set; }
        public long validationsize { get; set; }    

        // Accuracy on Testset from .net learner engine
        public double mlaccuracy { get; set; }

        // Error on Testset from .net learner engine
        public double mlerror { get; set; } 

        // Confusion matrix of Random values
        public string rndcfmatrix { get; set; }

        // Correct predictions / Total Predictions (Diagonal / Sum)
        public double rndaccuracy { get; set; }
        public double rndavgf1 { get; set; }

        // Matrix: Hits - Misses
        public double rndfitness { get; set; }

        // Decisions which fullfilled certainty expectations
        public string certaintymatrix { get; set; }

        // Model chosen probability threshold or certainty required
        public double certainty { get; set; }

        // Custom score validated by external class
        public double validatedscore { get; set; }

        // Custom Matrix
        public string ccfmatrix { get; set; }

        public double cavgf1 { get; set; }
        
        // Correct predictions / Total Predictions (Diagonal / Sum)
        public double caccuracy { get; set; }
        public long cpredictions { get; set; }

        // Custom Matrix Hits versus Misses
        public double cfitness { get; set; }

        // Runningstats on customError class, not used?
        public double cerrorsum { get; set; }
        public double cerrorcount { get; set; }
        public double cerrorstd { get; set; }
        public double cerrormean { get; set; }


        // Prediction Matrix, is a simulation of all predictions on the non trainingdata
        // Not collabpsed
        public string predictioncfmatrix { get; set; }
        public double predictionaccuracy { get; set; }
        public double predictionavgf1 { get; set; }

        // Running stats on prediction values (eventhought it is classes)
        public double predictionerror { get; set; }
        public double predictionmean { get; set; }
        public double predictionstd { get; set; }
        public double predictionmax { get; set; }
        public double predictionmin { get; set; }


        public string details { get; set; }
        public string features { get; set; }
        public double fitness { get; set; }
        public string hyperparms { get; set; }

        public double pnl { get; set; }
        public double netpnl { get; set; }
        public double fees { get; set; }
        public long positions { get; set; }
        public long wins { get; set; }
        public long losses { get; set; }

        public double kpi { get; set; } = double.NegativeInfinity;

        public Probe()
        {
        }


        public Dictionary<string, double> parseHyperParms()
        {
            if (this.hyperparms.Length == null || this.hyperparms.Length <= 2)
                return new Dictionary<string, double>();

            string trimmed = hyperparms.Trim('[', ']');

            return trimmed.Split(',').Select(part => part.Split('=')).ToDictionary(kv => kv[0], kv => double.Parse(kv[1]));
        }

        public Dictionary<string, double> parseFeatureImportance()
        {
            if (this.features.Length == null || this.features.Length <= 2)
                return new Dictionary<string, double>();

            string trimmed = features.Trim('[', ']');

            return trimmed.Split(',').Select(part => part.Split('=')).ToDictionary(kv => kv[0], kv => double.Parse(kv[1]));

        }
        public void buildConclusion()
        {
            this.details = "Model [" + this.trainer + "] Datapoints [" + this.datapoints + "] CAccuracy [" + this.caccuracy.Percent(2) + "]" + " @ " + this.certainty.Percent(0) + " making predctions ["+cpredictions+"] netpnl [" + this.netpnl.R(2) + "] with win/loss ratio ["+((double) wins/ (losses==0? 1: losses))+"]";
        }

        public double calculateSimulationKPI()
        {
            this.kpi = (double) this.netpnl;

            return this.kpi;
        }

        public double calculateMLKPI()
        {
            this.kpi = (double) this.caccuracy;

            return this.kpi;
        }

        public void save() => Cramos.get().db.upsert<Probe>(this);
 
        public void fillMatrix(Matrix m, bool pExtended)
        {

            m.add("ID", this.id);
            m.add("Progress", this.coverage.Percent());
            m.add("CAccuracy", this.caccuracy.Percent(0));
            m.add("CPredictions", this.cpredictions);
            m.add("CFitness", this.cfitness.R());
            m.add("kpi", this.kpi.R(2));
            m.add("Win/Loss", (this.losses == 0 ? (double)this.wins : (this.wins / this.losses)).R(2));
            m.add("Positions", this.positions);
            
            if (pExtended)
                m.add("Parms", this.hyperparms);

        }

        public void fillOtherMatrix(Matrix m)
        {
            m.add("Datapoints", this.datapoints);
            m.add("SplitMode", this.splitmode);
            m.add("Training Size", this.trainsize);
            m.add("Test Size", this.testsize);
            m.add("Validation Size", this.validationsize);
            m.add("Fixed Certainty", this.certainty.R(2));
     

        }
    }
}
