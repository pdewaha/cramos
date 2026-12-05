using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CramosLib.Pipeline.Labeling;

namespace Cramos
{
    public class LabelLamp : LampLight
    {
        public ILabelEngine engine;

        public LabelLamp(ILabelEngine pEngine, int pBinCount, int pBinDepth) : base(pBinCount, pBinDepth)
        {
            this.engine = pEngine;
            
        }

        public override (OPINION opinion, double fitness) evaluate(Job pJob, double pProgress)
        {
            //return (this.accountExperiment(pJob, pProgress, 0), 0);

            return (OPINION.OK, 0);

            /*if (this.set.filter.isOverheating())
                return (OPINION.BREAK, 0);*/

            var fitness = this.engine.getFitness();

            return (this.accountExperiment(pJob, pProgress, fitness), fitness);  
  

        
        }
             
    }
}
