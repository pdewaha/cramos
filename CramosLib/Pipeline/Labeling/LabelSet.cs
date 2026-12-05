using SharpLearning.Containers;

namespace Cramos
{/*
    public class LabelSet
    {
        public Params parameters;

        public SortedList<long, Label> data;
        private Binner bins;
        private DateTimeOffset minDate => data.Values.First().tag;
        private DateTimeOffset maxDate => data.Values.Last().tag;
        private double threshold;

        public LabelSet(Params pParameters)
        {
            parameters = pParameters;
            data = new SortedList<long, Label>();
            bins = new Binner(40);
        }


        public double getLabelFor(int pIndex, long pID)
        {

            if (data.ContainsKey(pID) == false)
                return 0;

            var fitness = data[pID].calculateFitness();

            if (fitness < threshold)
                return 0;

            return fitness * data[pID].direction;
        }

        public void add(Label pLabel)
        {
            data.Add(pLabel.id, pLabel);
        }

        public SortedList<long, Label> getSet() => this.data;
        
        public void normalize()
        {
            if (this.data.Count==0) 
                return;

            return;

            int expectation = (int)((maxDate - minDate).TotalHours * labelsPerHour.First());

            bins.classify(data.Select(x => x.Value));
            threshold = bins.evalThresholdFor(expectation);

            Log.info("LABELSET", "Normalized labels with target (" + labelsPerHour.First() + " labels/h) on (" + data.Count() + " #) to threshold (" + threshold + ")");
        }

        public long Size => this.data.Count;
    }    */
}
