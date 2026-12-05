using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class FlowCoherence
    {
        protected Cramos cramos;
        protected Dictionary<Type, long> last;
        protected Type[] types;

        public FlowCoherence(Cramos pCramos)
        {
            this.cramos = pCramos;
            this.last = new Dictionary<Type, long>();
            this.types = new Type[] {typeof(EXU) };
        }

        public bool isEligible(iUpdate pUpdate)
        {

            return true;

            if (pUpdate == null)
                return false;

            if (this.types.Contains(pUpdate.GetType()) == false)
                return true;

            var type = pUpdate.GetType();

            if (this.last.ContainsKey(type) == false)
                this.last.Add(type, 0);
            /*
            if (this.last[type] >= pUpdate.id)
            {
                return false;
            }

            this.last[type] = pUpdate.id;
            */
            return true;
        }

    }
}
