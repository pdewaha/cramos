using Dapper.Contrib.Extensions;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    [Table("experiment")]
    public class Experiment
    {
        [ExplicitKey]
        public long id { get; set; }
        public long simid { get; set; }
        public string strategy { get; set; }
        public Params parameters { get; set; }
        public decimal fees { get; set; }
        public decimal netpnl { get; set; }

        public double runtime { get; set; }
        public double accuracy { get; set; }

        public double fitness { get; set; }
        public string description { get; set; }

        public Experiment()
        {
        }

        public void fillMatrix(Matrix m, bool pAssetToo=false)
        {
            m.add("ID", this.id.ToString());
            m.add("#Assets", this.parameters.workitems.Length);

            if (pAssetToo)
                m.add("#Asset", this.parameters.workitems.limit(99));

            m.add("Fitness", this.fitness.R(3));
            m.add("Accuracy", this.accuracy.R(6));
            m.add("FFunc", this.parameters.fitness);
            m.add("Strategy".PadRight(16), this.strategy.PadRight(16));
            m.add("NetPNL", this.netpnl.R(6));
            m.add("Runtime", this.runtime.R(2));
        }

        public static Experiment from(Sim.SimPad pP)
        {
            return new Experiment()
            {
                id = pP.id,
                simid = pP.masterid,
                strategy = pP.parms.strategy,
                parameters = pP.parms,
                fees = pP.report.fees,
                netpnl = pP.report.netpnl,
                runtime = pP.runtime,
                fitness = pP.fitness,
                description = pP.parms.describeVars()
            };
        }
    }
}
