using Cramos;
using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    [Table("label")]
    public class Label
    {
        [ExplicitKey]
        public long id { get; set; }

        [ExplicitKey]
        public DateTimeOffset tag { get; set; }
        public int direction { get; set; }
        public double gain { get; set; }
        public double potential { get; set; } // if not taken profit how much was there to take until return below
        public double drawdown { get; set; }
        public double duration { get; set; }
        public double risk { get; set; }


        /**
         * | drawdown * duration * 0.1 * gain |
         * -------------------------
         *  | potential * gain |
         * 
         */
        public double calculateFitness()
        {
            return Math.Abs(Math.Max(drawdown, Settings.RISK_ASSESSMENT_IMPLIED_ON_GAIN * gain) * duration) / Math.Abs(potential * gain);
        }
    }
}
