using Dapper.Contrib.Extensions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    [Table("logentry")]
    public class LogEntry : ifHashable
    {

        [Key]
        public long id { get; set; }
        public DateTimeOffset datetime { get; set; }
        public int mode { get; set; }
        public int level { get; set; }
        public string tag { get; set; }
        public string message { get; set; }
        public string additional { get; set; }
      

        public long getHash()
        {
            return 0;
        }
    }
}
