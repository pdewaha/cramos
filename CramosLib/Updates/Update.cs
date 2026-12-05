//using Dapper.Contrib.Extensions;
using CsvHelper.Configuration.Attributes;
using Newtonsoft.Json;

using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
 
    abstract public class Update : iUpdate 
    {
      
        public long id { get; set; }
  
        public DateTimeOffset datetime { get; set; }

        public long? asset { get; set; }
     /*   [Key(3)]
        public short type { get; set; }*/

        [Ignore]
        [JsonIgnore]
        public long source { get; set; }

        [Ignore]
        [JsonIgnore]
        public bool isFromNetwork { get; set; }

        [Ignore]
        [JsonIgnore]
        public bool isRealtime { get; set; }

        public Update()
        {
        }

        public Update(DateTimeOffset pTS)
        {
            this.datetime = pTS;
        }

        public bool isLocal()
        {
            return isFromNetwork == false;
        }

      

        public int ToIndex(int pResolution = 1)
        {
            return (int)Utils.getIndex(this.datetime, pResolution);
        }

     

        public virtual long getHash()
        {
            return this.id;
        }
        
        public static iUpdate decode(Type pType, string pPayload)
        {
            //     Konsole.info("DECODING ("+pType.Name+") "+pPayload);

            return (iUpdate)JsonConvert.DeserializeObject(pPayload as String, pType);
        }

        public override string ToString()
        {
            return this.GetType().Name + " ID (" + this.id + ") TS (" + this.datetime.ms() + ") RID ("+/*(this.rid+*/") isLocal ("+this.isLocal()+")";
        }

    }
}
