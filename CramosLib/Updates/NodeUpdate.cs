using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class NodeUpdate : Update, ifSpoolable
    {     
        public enum TYPE
        {
             UPDATE, KILL, RESTART, KILLKILL
        };

        public int type;
        public long? planid;
        public long? runid;
        public long? pid;
        public double? progress;
        public string description;
        public string runner;
        public DateTimeOffset start;
        public string machine;
        public string label;
        public string container;
        public long memusage;
        public long datapoints;
        public int version;

        public NodeUpdate() : base()
        {
            var halt = true;
        }

        public NodeUpdate(TYPE pType) : base(Cramos.RealNow())
        {
            this.type = (int) pType;
        }

        public TYPE getType()
        {
            return (TYPE)this.type;
        }

        /*
        public override string ToString()
        {
            return ((TYPE) this.type).ToString()+" on request id ("+this.requestID+")";
        }
        */
    }
}
