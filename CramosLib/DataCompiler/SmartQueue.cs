using Databento.Client.Dbn;
using Databento.Client.Models;
using System.Collections;
using Tensorflow;

namespace Cramos
{
    public class SmartQueue 
    {
        public List<Record> records;
        
        public SmartQueue()
        {
            this.records = new();
        }
         

        async public Task Add<T>(DbnFileReader pReader) where T: class
        {
            var i = 0;
            await foreach (var record in pReader.ReadRecordsAsync())
            {
                i++;
                this.records.add(record);
                
                if (i % 1000000 == 0)
                    Log.debug("SQ", "SmartQueue advanced to seq (" + i.R() + ")");
            }              


            //Log.debug("DBNDATA", "Unwrapped with ("+i+") lines, for type ("+typeof(T).Name+")");
        }

        /*
        private void eval()
        {
            var next = entries.Select(x=>x.e).OrderBy(x => (x.Current as TardisCSVEntry).local_timestamp).FirstOrDefault();
            if (next != null)
            {
                idx = this.entries.FindIndex(x => x.e == next);
                (this.entries[idx.Value].e.Current as TardisCSVEntry).sequence = this.sequence++;

                if (this.sequence%1000000 == 0)
                    Log.debug("SQ", "SmartQueu advanced to seq ("+this.sequence.R()+")");
            }
            else
                idx = null;
        }
 */

    }
}
