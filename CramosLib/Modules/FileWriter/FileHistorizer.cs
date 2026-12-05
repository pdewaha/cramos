using Dapper;
using Dapper.Contrib.Extensions;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class FileHistorizer : Module
    {

        private Dictionary<string, FileWriter> writers;
        public FileHistorizer(Cramos pCramos) : base(pCramos)
        {
            this.writers = new Dictionary<string, FileWriter>();
        }

        async public override Task<bool> init()
        {
            return true;
        }


        async public virtual Task<bool> start()
        {
        
            if (await base.start() == false)
                return false;


            return true;
        }

        public FileWriter addDatasets(string pFilename)
        {
            return this.add("analytics/datasets", pFilename, FileWriter.FORMAT.CSV);
        }
         

        public FileWriter addLog(string pFilename)
        {
            return this.add("log", pFilename, FileWriter.FORMAT.CSV);
        }

        public FileWriter add(string pFolder, string pFilename, FileWriter.FORMAT pFormat)
        {
            var key = pFolder + "_" + pFilename;

            if (this.writers.ContainsKey(key))
                return this.writers[key];

            var filepath = this.mod<Storage>().getLocationFor(pFolder, pFilename);

            var writer = new FileWriter(this.cramos, filepath, pFormat, this.cramos.config.commitInterval, false);
            this.writers.Add(key, writer);
            writer.start();

            return writer;
        }

        public override bool receiveUpdate(iUpdate pUpdate)
        {
            return  base.receiveUpdate(pUpdate);
        }
    }
}
