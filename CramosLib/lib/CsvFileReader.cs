using CsvHelper;
using CsvHelper.Configuration;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public class CsvFileReader : IDisposable
    {
        private static bool FORCE_BYTE_APPROACH = false;
        private FileStream inStream;
        private GZipStream gzipStream;
        private TextReader textReader;
        private CsvReader csv;
        private MemoryStream memStream;
        public string path;
        private byte[] data;
        public int errors;

        public CsvFileReader(string pPath, byte[] data)
        {
            this.path = pPath;
            this.data = data;
            this.errors = 0;
        }   

        public void Dispose()
        {

            if (this.memStream != null)
                this.memStream.Dispose();

            if (this.textReader != null)
                this.textReader.Dispose();

            if (this.gzipStream != null)
                this.gzipStream.Dispose();

            if (this.inStream != null) 
                this.inStream.Dispose();
        }



        public bool checkIntegrity<T>() where T: TardisCSVEntry
        {

            try
            {

                var e = this.get<T>();

                if (e != null && e.Count()>0)
                    return true;
                    
            } catch (Exception e)
            {
                Log.debug("CSVFILEREADER", "Integrity check (" + typeof(T).Name + ") failed with ("+e.Message+")");
            }            

            return false;
        }


        public IEnumerable<T> get<T>() where T : class => this.path == null ? this.getFromMem<T>() : this.getFromFile<T>();

        private IEnumerable<T> getFromFile<T>() where T : class
        {
            if (Utils.GetFileSize(path) == 0)
                return null;

            if (FORCE_BYTE_APPROACH)
            {
                data = File.ReadAllBytes(this.path);
                return this.getFromMem<T>();
            }

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Encoding = Encoding.UTF8,
                Delimiter = ",",
                HasHeaderRecord = true,

                ReadingExceptionOccurred = (args) =>
                {

                    this.errors++;
                    Log.warning("CSVERROR", "Error reading csv file (" + this.path + ") at line (" + args.Exception.Message + ")");
                    return false;
                }
            };
 
            this.inStream = File.Open(path, FileMode.Open, FileAccess.Read);
            this.gzipStream = new GZipStream(inStream, CompressionMode.Decompress, false);
            this.textReader = new StreamReader(gzipStream);
            this.csv = new CsvReader(textReader, config);

            csv.Context.TypeConverterOptionsCache.GetOptions<decimal>().NumberStyles = NumberStyles.Number | NumberStyles.AllowExponent;
            csv.Context.TypeConverterOptionsCache.GetOptions<decimal?>().NumberStyles = NumberStyles.Number | NumberStyles.AllowExponent;

            return csv.GetRecords<T>();
        }
        private IEnumerable<T> getFromMem<T>() where T : class
        {        
      
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Encoding = Encoding.UTF8,
                Delimiter = ",",
                HasHeaderRecord = true,

                ReadingExceptionOccurred = (args) =>
                {
                    this.errors++;
                    Log.warning("CSVERROR", "Error reading csv file ("+this.path+") at line (" + args.Exception.Message + ")");
                    return false;
                }
            };

            this.memStream = new MemoryStream(this.data);
            this.gzipStream = new GZipStream(memStream, CompressionMode.Decompress, false);
            this.textReader = new StreamReader(gzipStream);
            this.csv = new CsvReader(textReader, config);


            return csv.GetRecords<T>();
        }
    }
}
