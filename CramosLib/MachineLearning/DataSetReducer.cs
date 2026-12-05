using MathNet.Numerics.Integration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class DataSetReducer
    {
        protected FeatureDataSet set;
        private long origSize;

        private Histogram labelAnalysis;
        private long streamFiltered;

        public DataSetReducer(Histogram pLabelA, FeatureDataSet pDS) 
        {
            this.labelAnalysis = pLabelA;
            this.set = pDS;
            this.origSize = pDS.Count;

        }

        public void execute(bool pRebalance)
        {

            this.filterHead();

            if (pRebalance) 
                this.rebalance();

            Log.info("FSET", "Reduced feature set from (" + origSize + ") to size (" + this.set.Count + ")");

            if (this.set.Count < 100)
                Log.warning("DSR", "!!!!! Low set size, maybe too much filtering on NaN & Infinite features, check feature logic in model");

        }

        private void rebalance()
        {
            var dominant = this.labelAnalysis.getDominantClass();
            var averageCount = this.labelAnalysis.Average(dominant);
            var domCount = this.labelAnalysis.getClassCount(dominant);
            var eliminationQuote = (long) ((double)domCount / (double) averageCount);

            Log.info("FSET", "DataSet reducer identified dominant class (" + dominant + ") with count (" + domCount + ") vs average ("+averageCount+"), elimination quote ("+eliminationQuote+")");

            var output = new FeatureDataSet(this.set.names);


            var labelAnalysis = new Histogram();

            for (long i = 0, k=0; i < this.set.Count; i++)
            {
                ref var dp = ref this.set.datapoints[i];

                if (dp.trainingdata > 0)
                    continue;

                if (dp.label.label != dominant || ++k % eliminationQuote == 0)
                {

                    labelAnalysis.push(dp.label.label);
                    output.datapoints.Add() = dp;
                } 
            }

            Log.info("REDUCER", "Reducer Finished");
            labelAnalysis.showDistributionGraph();

            this.set.takeOver(output);
        }

        public bool filter(ref DataPoint pDP)
        {
            return true;
        }

        public bool filterDirectFeatures(ArraySegment<double> pFeatures)
        {
            for (int i = 0; i < pFeatures.Count; i++)
            {
                if (double.IsInfinity(pFeatures[i]) || double.IsNaN(pFeatures[i]))
                {
                    streamFiltered++;
                    return true;
                }
            }

            return false;
        }

        private void filterHead()
        {
            while (this.set.datapoints.Count > 0 && Double.IsNaN(this.set.datapoints.top.label.label))
            {
                this.set.datapoints.pop();
            } 
        }
    }
}
