using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    [Table("tradingreport")]
    public class TradingReport : PerformanceReport
    {

        [ExplicitKey]
        public long asset { get; set; }

        public override void fillMatrix(Matrix pM)
        {
            
            pM.add("Asset", Cramos.get().getAssets().lookup(this.asset));
            
            base.fillMatrix(pM);
            
        }

    }
}
