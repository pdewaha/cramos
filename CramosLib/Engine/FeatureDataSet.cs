using Cramos.Framework.lib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Cramos
{
    public interface IFeatureDataSet
    {
        public long Count { get; }
        public ref DataPoint this[long i] { get; }   
        public void setLabelContext(int i);
        public string[] getFeatureNames();
    }

    public class FeatureDataSet : IFeatureDataSet
    {
        public const double UPPER_BOUND = 10e6;
        public const double LOWER_BOUND = -10e6;

        private ScalableStructure<double> featureBuffer;
        public ScalableStructure<DataPoint> datapoints { get; set; }
        private ScalableStructure<LabelData> labelBuffer;


        private const int INITIAL_LABEL_CAPACITY = 32;

        public DateTimeOffset? minimum { get; set; }
        public DateTimeOffset? maximum { get; set; }
        public string[] names { get; set; }
        public long Count => this.datapoints.Count;
        public int ActiveLabelContext;
        private int labelsPerDatapoint = 0;

        //public ref LabelData this[long i, int? k] => ref (this.data[i].labels[(k ?? this.activeLabelContext)]);

        private DataSetReducer dsr;

        public string[] getFeatureNames() => this.names;

        public FeatureDataSet(string[] pNames)
        {
            this.featureBuffer = new ScalableStructure<double>(pNames.Length);
            this.datapoints = new ScalableStructure<DataPoint>(1);
            this.names = pNames;
        }

        public void initLabelContext(int pLabelsPerDatapoint)
        {
            this.labelsPerDatapoint = pLabelsPerDatapoint;
            this.labelBuffer = new ScalableStructure<LabelData>(pLabelsPerDatapoint);
        }

        public void pop()
        {
            if (this.datapoints.Count <= 0)
                return;

            // Get the datapoint being removed to know how many features/labels to rollback
            long lastIdx = this.datapoints.Count - 1;
            var lastDatapoint = this.datapoints[lastIdx];

            // Rollback features
            if (lastDatapoint.features.Count > 0)
            {
                for (int i = 0; i < lastDatapoint.features.Count; i++)
                    this.featureBuffer.pop();
            }

            // Rollback labels
            if (lastDatapoint.labels.Count > 0)
            {
                for (int i = 0; i < lastDatapoint.labels.Count; i++)
                    this.labelBuffer.pop();
            }

            // Rollback datapoint
            this.datapoints.pop();
        }

        public void Clear()
        {
            this.datapoints.Clear();
            this.featureBuffer.Clear();
 
            this.minimum = null;
            this.maximum = null;
        }

        public ref DataPoint this[long i] => ref this.datapoints[i];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool write(Asset pAsset, EXU pX, double[] pFeatures)
        {

            if (this.dsr.filterDirectFeatures(pFeatures))
            {
                return false;
            }

            var delay = pAsset.instrumentMng.ActiveInstrument.metrics.get(MicroMetric.ID.TRADEDELAY).stat100.Mean;
            var ts = pX.clientDateTime;

            if (!this.minimum.HasValue)
                this.minimum = ts;

            if (!this.maximum.HasValue || this.maximum.Value < ts)
                this.maximum = ts;

            // Allocate features
            long featureStartIdx = featureBuffer.Count;
            for (int i = 0; i < pFeatures.Length; i++)
            {
                featureBuffer.Add() = Math.Max(LOWER_BOUND, Math.Min(UPPER_BOUND, pFeatures[i]));
            }

            // Allocate labels
            long labelStartIdx = labelBuffer.Count;
            for (int i = 0; i < this.labelsPerDatapoint; i++)
            {
                labelBuffer.Add();
            }

            ref DataPoint tmp = ref this.datapoints.Add();

            tmp.asset = pAsset.id;
            tmp.price = (double)pAsset.price;
            tmp.tickedprice = (double)(int)(pAsset.price / pAsset.priceprecision);
            tmp.tickedvolume = pX.isTrade ? tmp.tickedprice * pX.size : 0;
            tmp.delay = (long)delay;
            tmp.ts = ts;
            tmp.servertime = pX.serverDateTime;
            tmp.sequence = this.datapoints.Count;

            tmp.features = featureBuffer.GetSegment(featureStartIdx, pFeatures.Length);
            tmp.labels = labelBuffer.GetSegment(labelStartIdx, this.labelsPerDatapoint);

      
            if (this.dsr.filter(ref tmp))
            {
                this.pop();
                return false;
            }

            return true;
        }
 
        public void setReducer(DataSetReducer pDSR)
        {
            this.dsr = pDSR;
        }

        public void takeOver(FeatureDataSet pIn)
        {
            this.featureBuffer = pIn.featureBuffer;
            this.datapoints = pIn.datapoints;
            this.ActiveLabelContext = pIn.ActiveLabelContext;
            this.labelBuffer = pIn.labelBuffer;
        }
        /*
        public FeatureDataSet clone()
        {
            var result = new FeatureDataSet(this.names)
            {
                featureBuffer = this.featureBuffer.Clone(),
                datapoints = this.datapoints.Clone(),       
                labelsPerDatapoint = this.labelsPerDatapoint,
                labelBuffer = this.labelBuffer.Clone(),
            };     

            return result;
        }*/
 
        public void setLabelContext(int i)
        {
            this.ActiveLabelContext = i;
        }        
    }
}