using Microsoft.ML.Data;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public struct DataPoint
    {
        public static int ACTIVE_LABEL_CONTEXT = 0;

        public const int SIZE = sizeof(long)*20;
        [NoColumn]
        public long sequence;
        public long asset;
        public DateTimeOffset ts;        
        public long delay;
        public double price;
        public double tickedprice;
        public double tickedvolume;
        public DateTimeOffset servertime;
        public byte trainingdata;
        public ArraySegment<double> features;
        public ArraySegment<LabelData> labels;

        public ref LabelData label => ref labels.Array[labels.Offset + ACTIVE_LABEL_CONTEXT];

        public void setLabel(LabelData pLabel)
        {
            this.labels[ACTIVE_LABEL_CONTEXT] = pLabel;
        }

        //public DateTimeOffset servertime() => this.ts.AddMicroseconds(-this.delay);

        public static int getSize(int pFeatureLength) => SIZE + sizeof(double) * pFeatureLength;
        /**
         * | drawdown * duration * 0.1 * gain |
         * -------------------------
         *  | potential * gain |
         * 
         * 
         * 
         */
        /*
        public double calculateFitness()
        {
            return Math.Abs(Math.Max(drawdown, Settings.RISK_ASSESSMENT_IMPLIED_ON_GAIN * label) * duration) / Math.Abs(potential * label);
        }*/

    }
}
