using CryptoExchange.Net.CommonObjects;
using Databento.Client.Dbn;
using Databento.Client.Models;
using MemoryPack;
using MemoryPack.Compression;
using MessagePack;
using MessagePack.Resolvers;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Tensorflow.Operations.Activation;
using Tensorflow.Sessions;
using Terminal.Gui;

namespace Cramos
{
    public class Storage : Module
    {

        private Dictionary<string, StreamWriter> logfiles;

        public Storage(Cramos pCramos) : base(pCramos)
        {
            this.logfiles = new Dictionary<string, StreamWriter>();

        }

        public string getBinary()
        {
            return this.cramos.getOptions().binary;
        }

        async public override Task<bool> init()
        {
            if (this.getLocationFor(Settings.STORAGE_FILE_LOCATION)==null)
                this.cramos.exit(Exit.CODES.NO_STORAGE_FOLDER, "Couldn't locate storage folder");

            return true;
        }


        public DateTimeOffset? findFirstDataset(Asset pAsset, string pSuffix)
        {

            var start = new DateTimeOffset(2021, 11, 25, 0, 0, 0, TimeSpan.Zero); // Utils.roundToDay(Cramos.RealNow().AddDays(-Settings.MAX_DATASET_DEPTH-10));

            while (this.datasetExists(pAsset, start, pSuffix) == false || this.datasetSize(pAsset, start, pSuffix) < 1024)
            {
                start= start.AddDays(1);

                if (start >= Utils.roundToDay(Cramos.RealNow()))
                    return null;
            }

            return start;
        }

        public DateTimeOffset? findMostRecent(Asset pAsset, string pSuffix)
        {

            var start = Utils.roundToDay(Cramos.RealNow());

            while (this.datasetExists(pAsset, start, pSuffix) == false || this.datasetSize(pAsset, start, pSuffix) < 1024)
            {
                start = start.AddDays(-1);

                if (start < Utils.roundToDay(Settings.MINIMUM_DATASET_DEPTH))
                    return null;
            }

            return start;
        }


        public bool saveStrategy(Asset pAsset, UniqueAssetStrategy pStrategy)
        {

            return true;
        }

        public UniqueAssetStrategy loadStrategy(Asset pAsset)
        {

            return null;
        }
        public bool delete(string pSubFolder, string pFile = null)
        {
            try
            {
                File.Delete(this.getLocationFor(pSubFolder, pFile));
            } catch (Exception e) { 
           
                return false;
            }

            return true;
        }
        public List<string> getFilesRecursive(string pSubFolder, params string[] pSuffixes)
        {
            var extensions = new List<string>(pSuffixes);
            var vals = Directory.GetFiles(this.getLocationFor(pSubFolder, null), "*.*", SearchOption.AllDirectories);
            
            return vals.Where(f => extensions.Count==0 || extensions.FirstOrDefault(x=>f.EndsWith(x))!=null).ToList();
        }

        public List<string> getFilesInFolder(string pSubFolder, string pSuffix=null)
        {
            var folder = this.getLocationFor(pSubFolder, null);

            var result = new List<string>();

            foreach (var file in Directory.GetFiles(folder).Select(x=>Path.GetFileName(x)))
            {
                if (pSuffix==null || file.ToLower().EndsWith(pSuffix.ToLower()))
                    result.Add(file);

            }

            return result;
        }
        public List<string> getDirectoriesInFolder(string pSubFolder, string pSuffix = null)
        {
            var folder = this.getLocationFor(pSubFolder, null);

            return Directory.GetDirectories(folder).ToList();
        }

        public string getLocationFor(string pFolder, string pLocation=null, params string[] pSubFolder)
        {
            
            var folder = this.cramos.getOptions().folder.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar + pFolder.Replace("/", "-").Replace("\\", "-") + Path.DirectorySeparatorChar;

            foreach (var item in pSubFolder)
                if (item != null)
                    folder += item + Path.DirectorySeparatorChar;

            var file = folder + (pLocation != null ? pLocation.Replace('/', Path.DirectorySeparatorChar).Trim('/').Trim().Trim(Path.DirectorySeparatorChar) : "");

            try
            {

                if (Directory.Exists(Path.GetDirectoryName(file)) == false)
                    Directory.CreateDirectory(Path.GetDirectoryName(file));

            }
            catch (Exception e)
            {
                return null;
            }

            return file;
        }
        /*
        public DataFile loadFileDirect(string pFile) 
        {
            var filename = this.getFolderFor(Settins.STORAE_FILE_LOCATION, pFile);

            if (filename.EndsWith(Settings.PACK_FILE_EXTENSION) == false)
                filename += Settings.PACK_FILE_EXTENSION;

            if (File.Exists(filename) == false)
                return null;

            return MessagePackSerializer.Deserialize<DataFile>(Utils.readFile(filename));
        }
            
     */
        public bool saveFileSnapshot(Asset pAsset, DateTimeOffset pDay, Snapshot pFile)
        {
            return this.saveFile<Snapshot>(this.getLocationFor(Settings.STORAGE_FILE_LOCATION, getDataSetFilenameFor(pAsset, pDay, typeof(Snapshot).Name)), pFile);
        }

        public bool saveFileDatafile(Asset pAsset, DateTimeOffset pDay, DataFile pFile)
        {
            var EXUs = pFile.exus;

            var df = new DataFile()
            {
                asset = pFile.asset,
                sequence = pFile.sequence,
                created = Cramos.RealNow(),
                datetime = pFile.datetime,
                maximum = pFile.maximum,
                minimum = pFile.minimum,
            };

            var foundTypes = pAsset.getExchangeClient().feeds.getActiveFlags<EXU.TYPE>(); // new List<Feed.TYPE>() { Feed.TYPE.FUNDINGFEE, Feed.TYPE.ORDERBOOK, Feed.TYPE.LIQUIDATION, Feed.TYPE.TRADE, Feed.TYPE.QUOTE };

            foreach (var t in foundTypes)
            {
                df.exus = EXUs.Where(x => x.getFeedType() == t).ToList();

                if (/*(df.exus.Count() > 0) */ this.saveFile<DataFile>(this.getLocationFor(Settings.STORAGE_FILE_LOCATION, getDataSetFilenameFor(pAsset, pDay, t.ToString().ToLower())), df) == false)
                    return false;
            }

            return true;
        }

        public long getFileSize(string pSubFolder, string pFile)
        {
            return new FileInfo(this.getLocationFor(pSubFolder, pFile)).Length;
        }
        public long datasetSize(Asset pAsset, DateTimeOffset pTS, string pSuffix)
        {
            return this.getFileSize(Settings.STORAGE_FILE_LOCATION, getDataSetFilenameFor(pAsset, pTS, pSuffix));
        }

        public bool datasetExists(Asset pAsset, DateTimeOffset pTS, string pSuffix) 
        {            
            return File.Exists(this.getLocationFor(Settings.STORAGE_FILE_LOCATION, getDataSetFilenameFor(pAsset, pTS, pSuffix)));
        }

        public DateTime getDataSetModificationDate(Asset pAsset, DateTimeOffset pDay, Type pType)
        {
            var filename = getDataSetFilenameFor(pAsset, pDay, pType.Name);
            var ts = getFileModificationTime(Settings.STORAGE_FILE_LOCATION, filename);

            Log.debug(Settings.STORAGE_FILE_LOCATION, "Modification of (" + filename + ") is (" + ts + ")");

            return ts;
        }

        public DateTime getFileModificationTime(string pSubFolder, string pLocation)
        {
            return File.GetLastWriteTimeUtc(this.getLocationFor(pSubFolder, pLocation));
        }


        public static string getDataSetFilenameFor(Asset pAsset, DateTimeOffset pDay, string pSuffix)
        {
            var sep = Path.DirectorySeparatorChar;

            //return Cramos.get().mod<Storage>().getLocationFor(pRoot, pDate.ToString("yyyy-MM-dd") + "." + pType + ".csv.gz", pExchange + sep + pSymbol);
              return pAsset.getExchangeClient().getName() + sep + pAsset.symbol + sep + pDay.ToString("yyyy-MM-dd") + "." + pSuffix + Settings.PACK_FILE_EXTENSION;

            //return pAsset.getFQSymbol(true) + Path.DirectorySeparatorChar + pDay.ToString("yyyyMMdd") + "." + pSuffix + Settings.PACK_FILE_EXTENSION;
        }

        public StreamWriter getLogFile(string pFile)
        {

            lock (this.logfiles)
            {
                if (this.logfiles.ContainsKey(pFile) == false)
                    this.logfiles.Add(pFile, new StreamWriter(this.getLocationFor("log", pFile), true));
            }

            return this.logfiles[pFile];
        }

        async public override Task close()
        {
            await base.close();

            foreach (var writer in this.logfiles)
                writer.Value.Close();
        }

        public DataFile getDataFileFor(Asset pAsset, DateTimeOffset pDay, EXU.TYPE pTypes)
        {
            DataFile df = null;

            var activeFlags = pTypes.getActiveFlags().ToList().Intersect(pAsset.getExchangeClient().feeds.getActiveFlags());

            Log.debug("STORAGE", "Getting datafile with subsets ("+activeFlags.Select(x=>x.ToString()).limit(99)+")");

            foreach (var type in activeFlags)
            {
                var subset = type.ToString().ToLower();

                Log.debug("STORAGE", "Loading datafile and merging (" + subset + ") for (" + pAsset.fqsymbol + ") on (" + pDay.R() + ")");
                var location = this.getLocationFor(Settings.STORAGE_FILE_LOCATION, getDataSetFilenameFor(pAsset, pDay, subset));
                var datafile = this.loadDataSet<DataFile>(pAsset, location);
                //DataFileHelper.fromDBN(pAsset, location).GetAwaiter().GetResult();

                if (datafile == null || datafile.exus == null || datafile.exus.Count() == 0)
                    continue;

                if (df == null)
                    df = datafile;
                else
                    df.exus = Utils.mergeSort(df.exus, datafile.exus);
            }

            if (df == null)
                return null;

            foreach (var item in df.exus)
                item.asset = pAsset.id;

            df.exus = df.exus.OrderBy(x => x.id).ToList();

            return df;
        }

        public Snapshot getSnapshotFor(Asset pAsset, DateTimeOffset pDay)
        {
            var file = this.getLocationFor(Settings.STORAGE_FILE_LOCATION, getDataSetFilenameFor(pAsset, pDay, typeof(Snapshot).Name));

            return LoadCompressedJson<Snapshot>(file);  
        }

        /*
        public DataFile getDataFileFor<>(Asset pAsset, DateTimeOffset pDay, Type pType) where T : class
        {
            return DataFileHelper.fromDBN(pAsset, this.getLocationFor(Settings.STORAGE_FILE_LOCATION, getDataSetFilenameFor(pAsset, pDay, pType.Name)));
            //return this.loadDataSet<T>(pAsset, );
        }
        */
        private void write<T>(string pFile, object pDataSet) where T : class
        {
            using (var file = File.Create(pFile))
            using (BrotliStream compressor = new BrotliStream(file, CompressionMode.Compress))
            {
                MemoryPackSerializer.SerializeAsync(compressor, pDataSet as T).GetAwaiter().GetResult();
                //input.CopyTo(compressor);
            }
        }

        private bool saveFile<T>(string pFile, object pDataSet) where T: class
        {
            using (crono.start("SavingDataset"))
            {
                try
                {

                    if (File.Exists(pFile))
                        File.Delete(pFile);

                    if (typeof(T)==typeof(DataFile))
                        write<T>(pFile, pDataSet as T);

                    if (typeof(T) == typeof(Snapshot))
                    {


                        var settings = new JsonSerializerSettings
                        {
                            TypeNameHandling = TypeNameHandling.Auto,
                            Formatting = Formatting.Indented,
                            ReferenceLoopHandling = ReferenceLoopHandling.Ignore
                        };
                        /*
                                                string json = JsonConvert.SerializeObject(((Snapshot) pDataSet).iMng.active.metrics, settings);
                                                var sew = JsonConvert.DeserializeObject<Metrics>(json);42105263
                                                sew.wakeup();
                        */
                        
                        SaveCompressedJson(pFile, (Snapshot)pDataSet);
                        /*
                        var p = LoadCompressedJson<Snapshot>(pFile);

                        ((Snapshot)pDataSet).iMng.check();
                        Log.console("\n\n");
                        p.iMng.check();
                        */
                    }
                    
                }
                catch (Exception e)
                {
                    Log.error("DATACOMPILER", "Couldn't save file (" + pFile + ") with (" + e.Message + ")", e);
                }

            }
            return true;
        }
        public static void SaveCompressedJson(string filePath, Object pO)
        {
            var settings = new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.Auto,
                Formatting = Formatting.Indented,
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore
            };

            string json = JsonConvert.SerializeObject(pO, settings);

            using (FileStream fileStream = File.Create(filePath))
            using (GZipStream gzipStream = new GZipStream(fileStream, CompressionLevel.Optimal))
            using (StreamWriter writer = new StreamWriter(gzipStream, System.Text.Encoding.UTF8))
            {
                writer.Write(json);
            }
        }

        public static T LoadCompressedJson<T>(string filePath) where T: class
        {
            if (!File.Exists(filePath)) 
                return null;

            using (FileStream fileStream = File.OpenRead(filePath))
            using (GZipStream gzipStream = new GZipStream(fileStream, CompressionMode.Decompress))
            using (StreamReader reader = new StreamReader(gzipStream, System.Text.Encoding.UTF8))
            {
                return JsonConvert.DeserializeObject<T>(reader.ReadToEnd());
            }
        }

        private static readonly MessagePackSerializerOptions Options = MessagePackSerializerOptions.Standard
        .WithResolver(CompositeResolver.Create(
            // 1. Core Resolvers (Guid, DateTime, Enum, etc.)
            NativeDateTimeResolver.Instance,
            BuiltinResolver.Instance,

            // 2. PRIORITY: StandardResolver
            //    Handles [MessagePackObject] classes (like MoveStats) and supports private [Key] fields.
            StandardResolver.Instance,

            // 3. FALLBACK: ContractlessStandardResolver
            //    Handles POCOs (public classes) by name (JSON-style).
            //    CRITICAL: All classes serialized this way MUST BE PUBLIC.
            ContractlessStandardResolver.Instance
        ))
        // 4. LZ4 Compression (Critical for size)
        .WithCompression(MessagePackCompression.Lz4BlockArray);

        public static void SaveMessagePack<T>(string filePath, T data)
        {
            // Serialize to memory first, then write to file
            byte[] bytes = MessagePackSerializer.Serialize(data, Options);            

            Utils.writeFile(filePath, bytes);
        }

        public static T LoadMessagePack<T>(string filePath)
        {
            if (!File.Exists(filePath)) return default;

            byte[] bytes = File.ReadAllBytes(filePath);

            // This reconstructs the object graph, handling the private fields and readonly logic automatically
            return MessagePackSerializer.Deserialize<T>(bytes, Options);
        }

        
        private T loadDataSet<T>(Asset pAsset, string pFile) where T : class
        {
            try
            {
                if (File.Exists(pFile) == false)
                    return null;

                // Get decompressed ReadOnlySequence<byte> from ReadOnlySpan<byte> or ReadOnlySequence<byte>

                T result = null;
                using (var decompressor = new BrotliDecompressor())
                {
                    var decompressedBuffer = decompressor.Decompress(File.ReadAllBytes(pFile));
                    result = MemoryPackSerializer.Deserialize<T>(decompressedBuffer);
                } 
                //var datafile = MessagePackSerializer.Deserialize<T>(Utils.readFile(pFile));

                return result;

            }
            catch (Exception e)
            {
                Log.warning("BINARY", "Couldn't deserialize (" + pFile + ") with reason ("+e.Message+") stack ("+e.StackTrace+")");
                File.Delete(pFile);
                throw e;
            }

            return null;
        }

    }
}
