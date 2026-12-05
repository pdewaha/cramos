using Newtonsoft.Json;

using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
 
    public interface iUpdate : ifHashable, ifID
    {
       
        public long id { get; set; }
        public DateTimeOffset datetime { get; set; }
        public long? asset { get; set; }
     //   public short type { get; set; }
        [JsonIgnore]
        public long source { get; set; }

        [JsonIgnore]
        public bool isFromNetwork { get; set; }

        [JsonIgnore]
        public bool isRealtime { get; set; }
        public bool isLocal();
        public int ToIndex(int pResolution = 1);        
    }
}
