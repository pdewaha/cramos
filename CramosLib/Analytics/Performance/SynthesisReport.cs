using Dapper.Contrib.Extensions;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    [Table("synthesisreport")]
    public class SynthesisReport : PerformanceReport
    {

        public static SynthesisReport load(long pRunID)
        {
            return Cramos.get().db.get<SynthesisReport>(pRunID);
        }


        public static SynthesisReport Aggregate(long pRunID)
        {
            return Aggregate(Cramos.get().db.Query<TradingReport>("SELECT * FROM tradingreport WHERE id=@id", new { id = pRunID }));
        }

 
        public static SynthesisReport Aggregate(IEnumerable<PerformanceReport> pReports)
        {
            if (pReports.Count() == 0)
                return new SynthesisReport() { created = Cramos.RealNow() };

            var result = new SynthesisReport()
            {
                created = Cramos.RealNow(),
                id = pReports.First().id,
                fees = pReports.Sum(x => x.fees),
                apy = pReports.Average(x => x.apy),
                coverage = pReports.Average(x=>x.coverage),
                netgain = pReports.Average(x => x.netgain),
                netpnl = pReports.Sum(x => x.netpnl),
                netapy = pReports.Average(x => x.netapy),
                leverage = pReports.Average(x => x.leverage),
                gain = pReports.Average(x => x.gain),
                longs = pReports.Sum((x) => x.longs),
                shorts = pReports.Sum((x) => x.shorts),
                pnl = pReports.Sum((x) => x.pnl),
                positions = pReports.Sum((x) => x.positions),
                start = pReports.Min(x => x.start),
                stop = pReports.Max(x => x.stop),
                takeprofits = pReports.Sum(x => x.takeprofits),
                stoplosses = pReports.Sum(x => x.stoplosses),
                savings = pReports.Sum(x => x.savings),
                //   opentimemax = pReports.Max(x => x.opentimemax),
                //   opentimeaverage = pReports.Average(x => x.opentimeaverage),
                duration = pReports.Max(x => x.duration),
                buyholdentryprice = pReports.Average(x => x.buyholdentryprice),
                buyholdexitprice = pReports.Average(x => x.buyholdexitprice),
                buyholdpnl = pReports.Sum(x => x.buyholdpnl),
                maxloss = pReports.Min(x => x.maxloss),
                maxprofit = pReports.Max(x => x.maxprofit),
                maxcost = pReports.Max(x => x.maxcost),
                maxdrawdown = pReports.Max(x=>x.maxdrawdown),
                unrealized = pReports.Sum(x=>x.unrealized),

            };

            return result;
        }
    }
}
