using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Framework 
{
    public class MultiFileWriter
    {

        private Dictionary<Type, FileWriter> streams;
        private Cramos cramos;
        private string[] subfolders;
        private const int INTERVAL = 1000;

        public MultiFileWriter(Cramos c, params string[] pSubFolders) 
        {
            this.streams = new Dictionary<Type, FileWriter>();
            this.cramos = c;
            this.subfolders = pSubFolders;
        }

        public void allocate(Type pType, string pFile)
        {
            var writer = new FileWriter(this.cramos, this.cramos.mod<Storage>().getLocationFor(this.subfolders.First(), pFile+".csv", this.subfolders.Skip(1).ToArray()), FileWriter.FORMAT.CSV, INTERVAL, true);
            writer.start();
            this.streams.Add(pType, writer);
        }

        public void ingest<T>(T pObject)
        {
            if (this.streams.ContainsKey(pObject.GetType()))
                this.streams[pObject.GetType()].write(pObject);
        }
    }
}
