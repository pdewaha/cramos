using System;

namespace Cramos
{
    /// <summary>
    /// Stores label and metadata for a single hyperparameter configuration
    /// </summary>
    public struct LabelData
    {
        public float label;
        public float prediction;          // The actual label/prediction value
        public float gain;                // Trade gain if taken
        public int direction;             // 1 = up, -1 = down, 0 = neutral
        public float drawdown;            // Max drawdown during trade
        public float drawup;              // Max drawup during trade
        public float duration;            // Trade duration
        public float potential;           // Max potential gain
        public float certainty;           // Model confidence
        public double crossovers;
        public double cerror;
        public DateTimeOffset ts;
        public long assetId;
        public byte trainingData;         // 0=test, 1=train, etc.               
        
        public LabelData()
        {
            this.label = float.NaN;
            this.prediction = float.NaN;
            this.gain = float.NaN;
            this.direction = 0;
            this.drawdown = 0;
            this.drawup = 0;
            this.crossovers = 0;
            this.cerror = 0;
            this.duration = float.NaN;
            this.potential = float.NaN;
            this.certainty = float.NaN;
            this.trainingData = 0;
        }
    }
}