using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    abstract public class MLClassificationModel : GenericMLModel
    {

        
        public MLClassificationModel(string pSymbols) : base(pSymbols)
        { 
        }



        public abstract string[] CLASSES { get; }


        public virtual ConfusionMatrix adjustConfusionMatrix(ConfusionMatrix pM) => pM;

         
  
    }
}
