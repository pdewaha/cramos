namespace Cramos
{
    abstract public class LampLight
    {
        
        // Binning of progress, so similar progresses compete against each other.

        protected int limit;

        public enum OPINION
        {
            OK, BREAK, BAD
        };

        protected PerformanceBins rankings;

        public LampLight(int pBinCount, int pBinDepth)
        {
            this.rankings = new PerformanceBins(pBinCount, pBinDepth);
        }


        public abstract (OPINION opinion, double fitness) evaluate(Job pJob, double pProgress);

      
        protected OPINION accountExperiment(Job pJob, double pProgress, double pFitness)
        {
            pJob.fitness = pFitness;

            if (this.rankings.doesQualify(pProgress, pJob))
                return OPINION.OK;
 
            return pProgress == 1 ? OPINION.BAD : OPINION.BREAK;
        }


        public List<Job> getBest(int pLimit)
        {
            return this.rankings.getBest(pLimit);
        }
    }
}
