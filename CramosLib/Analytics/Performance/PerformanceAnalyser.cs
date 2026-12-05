using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class PerformanceAnalyser : co
    {
        protected long experimentID;
        protected List<PNL> pnls;
        protected List<double> durations;
        protected List<TradingReport> reports;

        public PerformanceAnalyser() : base()
        {
        }

        public SynthesisReport analyze(Run pRun, List<PNL> pPNLs)
        {
            try
            {
                this.experimentID = pRun.id;

                if (pPNLs == null)
                    this.pnls = this.db.loadPNLs(this.experimentID);
                else
                    this.pnls = pPNLs;

                this.reports = new List<TradingReport>();

                if (this.pnls==null)
                {
                    Log.info("PERFORMANCE", "No performance analysis possible, null positions");
                    return null;
                }


                foreach (var asset in pRun.workitems.Select(X=> Cramos.get().getAsset(X)))
                {
                    var group = this.pnls.Where(x => x.asset == asset.id);

                    var report = this.evaluateAsset(pRun, asset, group);
                    if (report == null)
                        throw new Exception("Couldn't generate report on run ("+pRun.id+")");

                    this.reports.Add(report);
                    this.db.upsert<TradingReport>(report);
                }


                var sr = SynthesisReport.Aggregate(this.reports);
                this.db.upsert<SynthesisReport>(sr);    

                return sr;
            } 
            catch (Exception ex)
            {
                Log.error("PERFORMANCE", "Couldn't analyze position performances (" + ex.Message + ")", ex);
            }

            return null;
        }

        private TradingReport evaluateAsset(Run pRun, Asset pAsset, IEnumerable<PNL> pnls)
        {
            try
            {
                this.durations = new List<double>();

                var report = new TradingReport() 
                { 
                    created=Cramos.RealNow(), 
                    id = pRun.id, 
                    asset = pAsset.id, 
                    coverage = (decimal)pRun.progress,
                };

                report.start = pRun.context.start.Value.ToDay();
                report.stop = pRun.context.stop.Value.ToDay().AddDays(1);

                report.duration = (decimal?)(report.stop.HasValue ? (report.stop.Value - report.start).TotalDays : (double?)null);

                if (pnls.Count() == 0)
                    return report;

                report.buyholdentryprice = pnls.First().price;
                report.fees = pnls.Sum(x => x.fees);

                foreach (var position in pnls)
                    this.evaluatePosition(report, position);

           /*     report.opentimemax = (decimal?)this.durations.Max();
                report.opentimeaverage = (decimal?)this.durations.Average();*/
                report.buyholdexitprice = pnls.Last().price;

                Log.console("LAST PRICE " + pnls.Last().price);

                report.buyholdpnl = report.buyholdexitprice - report.buyholdentryprice;
                
                report.maxloss = pnls.Max(x=> x.pnl < 0 ? Math.Abs(x.pnl) : 0);
                report.maxprofit = Math.Max(0, pnls.Max(x=>x.pnl));
                report.maxcost = pnls.Max(x => x.maxcost);
                report.maxdrawdown = pnls.Max(x => x.maxdrawdown); 
                report.leverage = pnls.Average(x => x.leverage);

                report.pnl = pnls.Sum(x=>x.pnl);
                report.savings = pnls.Where(x => x.pnl > 0m).Select(x => x.pnl * Settings.PROFIT_SAFETY_FACTOR).Sum();
                report.netpnl = report.pnl - report.fees ;
                report.unrealized = pnls.Last().unrealized;

                if (report.maxcost != 0 && report.duration.HasValue && report.duration.Value > 0)
                {
                    report.gain = report.pnl / report.maxcost;
                    report.apy = report.gain * (365m / report.duration.Value);
                    report.netgain = report.netpnl / report.maxcost;
                    report.netapy = report.netgain * (365m / report.duration.Value);
                }                

                return report;
            }
            catch (Exception e)
            {
                Log.error("PERFORMANCE", "Couldn't analyze position performances (" + e.Message + ")", e);
            }

            return null;
        }

        private void evaluatePosition(TradingReport pReport, PNL pEntry)
        {
                   
            if (pEntry.pnl < 0)
                pReport.stoplosses++;

            if (pEntry.pnl > 0)
                pReport.takeprofits++;

            if (pEntry.wasLong)
                pReport.longs++;

            if (pEntry.wasShort)
                pReport.shorts++;

            pReport.positions++;
        }

        public List<TradingReport> getReports()
        {
            return this.reports;
        }
    }
}
