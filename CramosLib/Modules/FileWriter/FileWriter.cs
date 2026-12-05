using CommandLine;
using CsvHelper;
using CsvHelper.Configuration;
using Dapper;
using Newtonsoft.Json;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace Cramos
{
    public class FileWriter : ConcurrentBlockWorker<object>
    {
        public enum FORMAT
        {
            CSV, NDJSON
        }

        private string filepath;
        private List<object> buffer;
        private FORMAT format;
        private SemaphoreSlim semaphore;
        private bool deleteIfExists;

        public FileWriter(Cramos pCramos, string pFilepath, FORMAT pFormat, int? pCommitInterval=null, bool pDeleteIfExists=false) : base(pCramos)
        {
            this.filepath = pFilepath;
            this.buffer = new List<object>();
            this.format = pFormat;
            this.semaphore = /*pOptionalSemaphore ?? */new SemaphoreSlim(1);
            this.interval = pCommitInterval ?? Settings.COMMIT_INTERVAL; 
            this.deleteIfExists = pDeleteIfExists;
        }


        async public override Task<bool> init()
        {
            if (await base.init() == false)
                return false;

            return true;
        }

        async public override Task<bool> start()
        {
            this.bufferSize = 2000000;
            //this.interval = 5000;

            return await base.start();
        }

        public override bool callback(object[] pPayload)
        {
         //   Log.console("CALLBACK WITH (" + pPayload.Count() + ")");

            this.buffer.AddRange(pPayload);

            if (tryWrite())
                    this.buffer.Clear();
         
            return true;
        }

        private void probeDeletion()
        {
            if (this.deleteIfExists && File.Exists(this.filepath))
                File.Delete(this.filepath);

            this.deleteIfExists = false;
        }

        private bool writeCSV()
        {
            this.probeDeletion();


            if (File.Exists(this.filepath) == false)
            {
                using (var writer = new StreamWriter(this.filepath))
                using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture))
                {
                    csv.WriteRecords(this.buffer);
                }
            }
            else
            {
                var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HasHeaderRecord = false,
                };

                using (var stream = File.Open(this.filepath, FileMode.Append))
                using (var writer = new StreamWriter(stream))
                using (var csv = new CsvWriter(writer, config))
                {
                    csv.WriteRecords(this.buffer);
                }
            }

            return true;
        }

       
        private bool writeNDJSON()
        {
            this.probeDeletion();

            if (File.Exists(this.filepath) == false)
            {
                using (var writer = new StreamWriter(this.filepath)) 
                {
                    foreach (var item in this.buffer)
                        writer.WriteLine(JsonConvert.SerializeObject(item));
                }
            }
            else
            {
           
                using (var stream = File.Open(this.filepath, FileMode.Append))
                using (var writer = new StreamWriter(stream))
                {
                    foreach (var item in this.buffer)
                        writer.WriteLine(JsonConvert.SerializeObject(item));
                }
            }

            return true;
        }

        private bool tryWrite()
        {
            try
            {
                this.semaphore.Wait();

                if (this.format == FORMAT.CSV)
                {
                    return this.writeCSV();
                }

                if (this.format == FORMAT.NDJSON)
                {
                    return this.writeNDJSON();
                }

           
            } catch (Exception e)
            {
                Log.error("FILEWRITER", "Couldn't write to (" + this.filepath + ")", e);
                return false;
            }
            finally
            {
                this.semaphore.Release();
            }

            return true;
        }

        public void write(EXU pTrade)
        {
            base.enqueue(pTrade);
        }

        public void write(object pOther)
        {
            base.enqueue(pOther);
        }

        public void write(string pLine)
        {
            base.enqueue(pLine);
        }
       
    }
}
