using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class SimulationLamp : LampLight
    {
        
        public SimulationLamp(int pBinCount, int pLimit) : base(pBinCount, pLimit)
        {
   
        }

        public override (OPINION opinion, double fitness) evaluate(Job pJob, double pProgress)
        {
       
            if (pJob.report == null)
            {
//                Log.info("LAMPLIGHT", "Experiment faulty, no report, ignoring");
                return (OPINION.BAD, 0);
            }

            if (pJob.parameters.fitness == null)
                pJob.parameters.fitness = "netpnl";

            var fitness = this.calcFitness(pJob.parameters.fitness, pJob.report);

            var r = this.accountExperiment(pJob, pProgress, fitness);
            
         //   Log.file("lamp", "Account experiment ("+pJob.id+") lead to "+r+" with fitness "+fitness);

            return (r, fitness);
        }

        public void log() { this.rankings.logBins(); }
        // higher is betters
        private double calcFitness(string pFitnessFunction, SynthesisReport pReport)
        {

            switch (pFitnessFunction)
            {
                case "netpnl":
                    return this.fitnessByNetPNL(pReport);

                case "pnl":
                    return this.fitnessByPNL(pReport);

                case "robust":
                    return this.fitnessByRobustness(pReport);

            }

            return double.NaN;
        }

        public double fitnessByNetPNL(PerformanceReport pPerformanceReport)
        {
            return (double) pPerformanceReport.netpnl;
        }
        public double fitnessByPNL(PerformanceReport pPerformanceReport)
        {
            return (double)pPerformanceReport.pnl;
        }

        public double fitnessByRobustness(PerformanceReport pPerformanceReport)
        {
            return (double) ((double?)pPerformanceReport.maxloss ?? double.NaN);
        }
    }
}
