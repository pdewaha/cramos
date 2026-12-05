using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public abstract class Module: co, IReceivable
    {
     
        protected bool active;
        
        public Module(Cramos pCramos) : base()
        {
            active = false;
        }

        public Cramos getCramos()
        {
            return this.cramos;
        }

        async public virtual Task<bool> start()
        {
            this.active = true;

            return true;
        }


        public bool isActive()
        {
            return this.active;
        }

        public T mod<T>() where T : Module
        {
            return this.cramos.mod<T>();
        }
     

        public virtual bool flush()
        {
            return true;
        }

        abstract public Task<bool> init();        


        async public virtual Task close()
        {


        }
       

        public virtual bool receiveUpdate(iUpdate pUpdate)
        {
            return true;
        }

        protected void assert(bool pAssertion, string pMessage)
        {
            if (pAssertion == false)
                throw new Fail(pMessage);
        }
    }
}
