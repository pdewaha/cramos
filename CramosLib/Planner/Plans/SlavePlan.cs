using CryptoExchange.Net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.AccessControl;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Operations.Activation;

namespace Cramos
{
    abstract public class SlavePlan : Plan
    { 
        async public override Task<bool> executeRun(Run pRun)
        {

            if (await base.executeRun(pRun) == false)
                throw new Fail("Base run failed");
       
            this.run.datapoints = 0;
            this.run.finished = null;

            return true;             
        } 

        public override bool runProcessActivated(Run pRun)
        {
            if (base.runProcessActivated(pRun) == false)
                return false;

            return true;
        }


        public override bool runFinished(Run pRun)
        {
        
            if (base.runFinished(pRun) == false)
                return false;

         
            return true;
        }    
    }
}
