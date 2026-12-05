using Cramos.Commands;
using FreeRedis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public class Report
    {
        public static (int launches, SynthesisReport report) onStrategy(long pID)
        {

            var runners = Cramos.get().db.Query("SELECT id as strategy from run where runtype = @runtype and context->'id' is not null and context->> 'id' = @id", new { id = pID.ToString(), runtype=typeof(Trader).Name });
            if (runners == null || runners.Count() == 0)
                return (0, null);

            var reports = Cramos.get().db.Query<SynthesisReport>("SELECT * from synthesisreport");
            if (reports == null)
                return (runners.Count(), null);

            return (runners.Count(), SynthesisReport.Aggregate(reports));
        }

        public static SynthesisReport getCachedSynthesisReport(long pID)
        {
            return Cramos.get().db.get<SynthesisReport>(pID);
        }

        public static SynthesisReport reportOn(Run pRun, bool pSinglePositionsToo = false)
        {
            try
            {

                if (pSinglePositionsToo)
                {
                    var positions = Cramos.get().db.loadPNLs(pRun.id);
                    if (positions.Count() > 0)
                    {
                        var m = new Matrix(15, true);
                        foreach (var pos in positions)
                            pos.fillMatrix(m);

                        Log.console("\nClosed Positions:\n", true, false);
                        m.printVertical(x => Log.console(x), 33);
                    }
                    else
                        Log.console("\nNo closed Positions:", true, false);
                }

                var analyzer = new PerformanceAnalyser();

                var finalReport  = analyzer.analyze(pRun, null);

                if (finalReport!=null)
                    Report.Performance(analyzer.getReports().ToArray(), finalReport, true);

                return finalReport;
            }
            finally
            {
            }

            return null;
        }

        public static void Performance(TradingReport[] pReports, SynthesisReport pFinalPerformanceReport, bool pEnumerate=true)
        {

            if (pReports.Count() == 0)
            {
        //        Log.info("REPORT", "\nNo positions found to analyze");
                return;
            }

            Log.console("\n\nAggregated performance", true, false);


            var m = new Matrix(12, pEnumerate);

            foreach (var report in pReports.OrderByDescending(x => x.pnl))
            {
                report.fillMatrix(m);
            }

            if (pFinalPerformanceReport!=null && pReports.Count() > 1)
            {
                m.addRow();
                m.add("Asset", "*");
                pFinalPerformanceReport.fillMatrix(m);
            }

            m.printVertical(x => Log.console(x, true));
        }
    }
}
