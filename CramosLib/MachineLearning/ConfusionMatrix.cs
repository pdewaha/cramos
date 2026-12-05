using Microsoft.CodeAnalysis.CSharp.Syntax;
using SharpLearning.Containers;
using System;

namespace Cramos
{
    public class ConfusionMatrix
    {
        public int[,] Matrix { get; private set; }
        public int NumClasses { get; private set; }
        
        private List<string> labels;
        private int index;

        public Dictionary<string, int> lookup;

        public ConfusionMatrix(IEnumerable<string> pLabels = null)
        {
            this.index = 0;
            this.lookup = new Dictionary<string, int>();
            this.NumClasses = pLabels.Count();
            this.Matrix = new int[NumClasses, NumClasses];

            if (pLabels != null)
            {
                this.labels = pLabels.ToList();
                int i = 0;
                foreach (var item in pLabels)
                {
                    this.lookup.Add(item, i++);
                }
            }
        }
        public ConfusionMatrix(int numClasses)
        {
            this.index = 0;
            this.lookup  = new Dictionary<string, int>();
            this.NumClasses = numClasses;
            this.Matrix = new int[numClasses, numClasses];          
        }

        private int getIndexFor(string pClass)
        {
            try
            {
                if (this.lookup.ContainsKey(pClass) == false)
                {
                    if (this.labels != null && this.labels.Contains(pClass) == false)
                        throw new Exception("Illegal class (" + pClass + "), allowed (" + string.Join(",", this.labels) + ")");

                    this.lookup.Add(pClass, this.index++);
                }
            } catch
            {
                var b = true;
            }
            return this.lookup[pClass]; 
        }


        public void IncrementValue(double actualClass, double predictedClass, int pHowMuch = 1)
        {/*
            if (double.IsNaN(actualClass))
                actualClass = this.get
                    */

            if (double.IsNaN(predictedClass)==false)
                IncrementValue((int) actualClass, (int) predictedClass, pHowMuch);
        }

        public void IncrementValue(int actualClass, int predictedClass, int pHowMuch = 1)
        {
            
            if (actualClass < 0 || predictedClass < 0 || actualClass>=this.NumClasses || predictedClass >= this.NumClasses)
                throw new Exception("Illegal int class actual (" + actualClass + ") or pred (" + predictedClass + "), max is (" + (this.labels.Count - 1) + ")");
 
            Matrix[actualClass, predictedClass]+=pHowMuch;
 
        }

        public void IncrementValue(string actualClass, string predictedClass, int pHowMuch = 1)
        {
            Matrix[this.getIndexFor(actualClass), this.getIndexFor(predictedClass)]+=pHowMuch;
        }


        public void PrintMatrix(Action<string> output)
        {
            output(this.ToString());
        }

        public override string ToString() => this.ToString(null);

        public string ToString(List<string> pOrder)
        {
            var size = 12;

            var result = ""; // "Pred=>rows, Actual=>columns\n"; 

            result += "".PadRight(size);

            var order = pOrder;
         
            if (order != null)
            {
                var tmp = new Dictionary<string, int>();

                foreach (var p in order)
                    if (this.lookup.ContainsKey(p))
                        tmp.Add(p, lookup[p]);

                this.lookup = tmp;
            }

             
            var labels = order!=null || this.labels!=null ? this.lookup : this.lookup.OrderBy(x => x.Key).ToDictionary();

            foreach (var h in labels)
                result += h.Key.PadRight(size);

            result += "(actual)\n";

            foreach (var v in labels)
            {
                result += v.Key.PadRight(size);

                var i = v.Value;

                foreach (var h in this.lookup)
                {
                    var j = h.Value;
                    result += this.Matrix[j,i].ToString().PadRight(size);
                }
                result += "\n";
            }


            result += "(pred.)\n";
            result += "Total: " + this.Total + "\t Accuracy: " + this.Accuracy.Percent(2)+"\n";

            return result;
        }


        public int Total
        {
            get
            {
                int total = 0;
                for (int i = 0; i < NumClasses; i++)
                {
                    for (int j = 0; j < NumClasses; j++)
                    {
                        total += Matrix[i, j];
                    }
                }
                return total;
            }
        }

        public double Accuracy
        {
            get
            {
                int correct = 0;
                for (int i = 0; i < NumClasses; i++)
                {
                    correct += Matrix[i, i];
                }

               
                return (double)correct / Total;
            }
        }

        public double Precision(int classIndex)
        {
            int truePositive = Matrix[classIndex, classIndex];
            int falsePositive = 0;
            for (int i = 0; i < NumClasses; i++)
            {
                if (i != classIndex)
                {
                    falsePositive += Matrix[i, classIndex];
                }
            }
            return (double)truePositive / (truePositive + falsePositive);
        }

        public double Recall(int classIndex)
        {
            int truePositive = Matrix[classIndex, classIndex];
            int falseNegative = 0;
            for (int i = 0; i < NumClasses; i++)
            {
                if (i != classIndex)
                {
                    falseNegative += Matrix[classIndex, i];
                }
            }
            return (double)truePositive / (truePositive + falseNegative);
        }

        public double F1Score(int classIndex)
        {
            double precision = Precision(classIndex);
            double recall = Recall(classIndex);
            return 2 * (precision * recall) / (precision + recall);
        }

        public double MacroAverageF1Score()
        {
            double totalF1 = 0;
            for (int i = 0; i < NumClasses; i++)
            {
                totalF1 += F1Score(i);
            }
            return totalF1 / NumClasses;
        }

        private string getLabelForIndex(int i)
        {
            foreach (var item in this.lookup)
                if (item.Value == i)
                    return item.Key;

            throw new Exception("Unknown label for key ("+i+")");
        }

        public double Hits
        {
            get
            {
                int correct = 0;
                for (int i = 0; i < NumClasses; i++)
                {
                    correct += Matrix[i, i];
                }
                return (double)correct;
            }
        }
        public double Misses => this.Total - Hits; 

        public ConfusionMatrix ignorePrediction(params string[] pTargets)
        {

            var current = this;

            foreach (var target in pTargets)
            {
                var result = new ConfusionMatrix(current.labels);
                for (int i = 0; i < current.NumClasses; i++)
                {
                    for (int j = 0; j < current.NumClasses; j++)
                    {
                        if (current.getLabelForIndex(j) != target)
                            result.IncrementValue(current.getLabelForIndex(i), current.getLabelForIndex(j), current.Matrix[i, j]);
                    }
                }

                current = result;
            }

            return current;
        }

        public ConfusionMatrix ignoreReality(params string[] pTargets)
        {

            var current = this;

            foreach (var target in pTargets)
            {
                var result = new ConfusionMatrix(current.labels);
                for (int i = 0; i < current.NumClasses; i++)
                {                    
                    for (int j = 0; j < current.NumClasses; j++)
                    {
                        if (current.getLabelForIndex(i) != target)
                            result.IncrementValue(current.getLabelForIndex(i), current.getLabelForIndex(j), current.Matrix[i, j]);
                    }
                }

                current = result;
            }

            return current;
        }

        public ConfusionMatrix collapse(string target, params string[] classes)
        {
            var cs = new List<string>(classes);
            if (cs.Contains(target) == false)
                cs.Add(target);

            var targetCount = this.NumClasses - (cs.Count() - 1);
            var result = new ConfusionMatrix(this.labels.Select(x=>cs.Contains(x) ? target : x).Distinct().ToArray());

            var dict = new Dictionary<string, string>();
             
            foreach (var item in this.lookup)           
                dict.Add(item.Key, cs.Contains(item.Key) ? target : item.Key);


            for (int i = 0; i < this.NumClasses; i++) 
            {
                for (int j = 0; j < this.NumClasses; j++) 
                {
                    result.IncrementValue(dict[this.getLabelForIndex(i)], dict[this.getLabelForIndex(j)], this.Matrix[i,j]);
                }
            }

            return result;
        }


        public static ConfusionMatrix from(ObservationTargetSet pObservations, double[] pPredictions, string[] pClasses)
        {
            var m = new ConfusionMatrix(pClasses);

            var targets = pObservations.Targets;

            for (int i = 0; i < targets.Length; i++)
                m.IncrementValue(targets[i], pPredictions[i]);

            return m; 
        }
    } 
}