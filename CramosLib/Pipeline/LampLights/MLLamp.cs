using Microsoft.ML.AutoML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class MLLamp : LampLight 
    {
        
        public MLLamp(int pBinCount, int pBinDepth) : base(pBinCount, pBinDepth)
        {
   
        }

        public override (OPINION opinion, double fitness) evaluate(Job pJob, double pProgress)
        {
            var fitness = pJob.model.accuracy;

            return (this.accountExperiment(pJob, pProgress, fitness), fitness);  
        }      
    }

    public class MLLamp<T> : LampLight where T : class
    {

        public MLLamp(int pBinCount, int pBinDepth) : base(pBinCount, pBinDepth)
        {

        }

        public override (OPINION opinion, double fitness) evaluate(Job pJob, double pProgress)
        {/*
            if (ModelRegistry.get().haveMLModels == false)
                return (this.accountExperiment(pJob, pProgress, 1), 1);
        
            var fitness = pJob.models.getAccuracySum();

            return (this.accountExperiment(pJob, pProgress, fitness), fitness);  */
            return (this.accountExperiment(pJob, pProgress, 0), 0);
        }
    }
}
