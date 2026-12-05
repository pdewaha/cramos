using MemoryPack;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class co
    {
        [MemoryPackIgnore]
        protected Cramos cramos => Cramos.get();

        protected T mod<T>() where T : Module => this.cramos.mod<T>();

        [MemoryPackIgnore]
        public DB db
        {

            get
            {
                return this.mod<DBMS>().getFor(this.GetType());
            }
        }

        public co()
        {

        }    


        protected void requestPrivateDBAccessor()
        {
            this.mod<DBMS>().requestPrivateDBAccessor(this);
        }
    }
}
