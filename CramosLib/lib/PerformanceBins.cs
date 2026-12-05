using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using static Cramos.LampLight;

namespace Cramos
{
    public class PerformanceBins
    {
        protected int binSize;
        protected List<List<pad>> ranking;
        public class pad
        {
            public pad(Job pJob)
            {
                this.job = pJob;
                this.fitness =  pJob.fitness;
            }

            public double fitness;
            public Job job;
        }

        public PerformanceBins(int pBinCount, int pBinSize)
        {
            this.ranking = new List<List<pad>>();
            for (var i = 0; i < pBinCount; i++)
                this.ranking.Add(new List<pad>());

            this.binSize = pBinSize;
        }

        private int getIndex(double pInterval)
        {
            return (int)Math.Round(Math.Max(0, Math.Min(1, pInterval)) * (this.ranking.Count - 1));
        }
        public bool doesQualify(double pProgress, Job pJob)
        {
            var index = this.getIndex(pProgress);

            this.ranking[index] = this.ranking[index].Where(x => x.job.id != pJob.id).ToList();

            this.ranking[index].Add(new pad(pJob));

            this.ranking[index] = this.ranking[index].OrderByDescending(x => x.fitness).Take(this.binSize).ToList();

            var didQualify = this.ranking[index].Where(x => x.job.id == pJob.id).Count() > 0;

            Log.file("lamplight", "Job (" + pJob.id + ") with fitness (" + pJob.fitness + ") at progress (" + pProgress.Percent() + ") which is bin ("+index+") did qualify ("+didQualify+")");
          //  logBins();
            return didQualify;
        }

        public void logBins()
        {
            for (var i = 0; i < this.ranking.Count; i++)
            {
                var content = this.ranking[i].Select(x => x.job.id + "> " + x.fitness.R()).limit(25);
                 Log.debug("lamplight", "BIN [" + i + "], contains (" + content + ") vs (" + this.binSize + ") allowed");
            }

        }

        public List<Job> getBest(int pLimit)
        {
            var index = this.getIndex(1);
            var result = this.ranking[index].OrderByDescending(x => x.fitness).Select(x => x.job).Take(pLimit).ToList();
            return result;
        }
    }
}
