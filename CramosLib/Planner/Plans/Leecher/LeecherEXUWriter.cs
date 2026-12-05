using CryptoExchange.Net.CommonObjects;
using CsvHelper;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.FSharp.Core.CompilerServices;
using Microsoft.ML.Trainers.FastTree;
using Microsoft.VisualBasic;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Dynamic;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.WebSockets;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Schema;
using Tensorflow;
using Tensorflow.Operations.Activation;
using static Cramos.Commands.test;
using static Google.Protobuf.Reflection.SourceCodeInfo.Types;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Cramos
{
    public class LeecherEXUWriter
    {
        public static int DATASET_DEPRECATION_IN_DAYS = 4;

         
        public static void cleanUp()
        {
            var files = Cramos.get().mod<Storage>().getFilesInFolder(Settings.SLOGS_FOLDER_NAME, ".exus");

            Log.info("StreamLogger", "Have (" + files.Count() + ") files in folder, checking..");

            var totalSize = 0l;
            var count = 0;
            foreach (var file in files)
            {
                if (Cramos.get().mod<Storage>().getFileModificationTime(Settings.SLOGS_FOLDER_NAME, file) < Cramos.RealNow().AddDays(-DATASET_DEPRECATION_IN_DAYS))
                {
                    Log.debug("StreamLog", "Dataset (" + file + ") deprecated, deleting");
                    Cramos.get().mod<Storage>().delete(Settings.SLOGS_FOLDER_NAME, file);
                }
                else
                {
                    count++;
                    totalSize += Cramos.get().mod<Storage>().getFileSize(Settings.SLOGS_FOLDER_NAME, file);
                }
            }

            Log.info("StreamLog", "Finished cleaning with (" + count + ") datasets left, with a size of (" + Utils.memPretty(totalSize) + ")");
        }
          
         
        public static List<EXU> read(Asset pAsset, DateTimeOffset pDay)
        {
            using (crono.start("StreamSynchUp"))
            {
                var location = Cramos.get().mod<Storage>().getLocationFor(Settings.SLOGS_FOLDER_NAME, getFilename(pAsset, pDay));

                var exus = readRaw(location);

                if (exus == null)
                    return null;

                var baseSequence = Utils.generateSequenceBase(pDay, true);

                foreach (var item in exus)
                    item.id = (ulong)baseSequence++;

                return exus;
            }

            return null;
        }

        public static string getFilename(Asset pAsset, DateTimeOffset pDay)
        {
            return pAsset.getFQSymbol(true) + "_" + pDay.ToString("yyyy_MM_dd") + ".exus";
        }


        public static void commit(IEnumerable<EXU> pPayload)
        {

            foreach (var items in pPayload.GroupBy(x => x.asset))
            {
                var asset = Cramos.get().getAsset(items.Key);
                if (asset != null)
                {
                    var filename = Cramos.get().mod<Storage>().getLocationFor(Settings.SLOGS_FOLDER_NAME, getFilename(asset, Cramos.RealNow()));

                    write(items.ToList(), filename);
                }
            }
        }


        public static bool write(List<EXU> pExus, string pFilelocation)
        {

            var items = pExus.Where(x => x != null).ToList();

            if (items == null || items.Count() == 0)
                return true;

            //     Log.debug("SLOGS", "Request write for (" + pFilelocation + ") with (" + items.Count() + ") items");

            using (var stream = File.Open(pFilelocation, FileMode.Append))
            {
                using (var writer = new BinaryWriter(stream))
                {
                    try
                    {

                        var payload = MemoryPack.MemoryPackSerializer.Serialize(items);
                        var magiccookie = BitConverter.GetBytes(payload.Length);
                        var buffer = new byte[payload.Length + magiccookie.Length];
                        magiccookie.CopyTo(buffer, 0);
                        payload.CopyTo(buffer, magiccookie.Length);
                        writer.Write(buffer);

                        Log.debug("SLOGS", "Writing on file (" + pFilelocation + ") a magicecookie of size (" + BitConverter.ToString(magiccookie.ToArray()) + ") = (" + payload.Length + ")");
                    }
                    finally
                    {
                        writer.Close();
                    }

                }
            }

            Log.debug("SLOGS", "Wrote (" + pFilelocation + ") with (" + items.Count() + ") items");

            return true;
        }



        public static List<EXU> readRaw(string pLocation)
        {
            var result = new List<EXU>();

            if (File.Exists(pLocation) == false)
            {
                Log.debug("StreamLog", "Couldn't find file (" + pLocation + ")");
                return null;
            }

            var buffer = File.ReadAllBytes(pLocation);

            Log.debug("STREAMLOG", "Read stream log buffer (" + pLocation + ") of size (" + buffer.Length + ")");

            var ro = new ReadOnlySpan<byte>(buffer, 0, buffer.Length);

            int pointer = 0;
            int items = 0;
            while (pointer < buffer.Length)
            {
                var bufs = ro.Slice(pointer, sizeof(int));
                var size = BitConverter.ToInt32(bufs.ToArray(), 0);

                pointer += sizeof(int);

#if !RELEASE
                //Log.debug("SLOGS", "File (" + pLocation + ") at magic cookie of ("+ BitConverter.ToString(bufs.ToArray()) +") (" + size + ")");
#endif
                if (size == null || pointer + size > buffer.Length)
                    throw new Exception("File corrupted error (" + pLocation + ")");

                var exus = MemoryPack.MemoryPackSerializer.Deserialize<List<EXU>>(ro.Slice(pointer, size));

                if (exus == null)
                    throw new Exception("Couldn't deserialize pack of size (" + size + ")");

                if (exus.Count() > 0)
                    result.AddRange(exus);

                pointer += size;
            }

            Log.debug("StreamLog", "Read (" + result.Count() + ") entries from (" + pLocation + ")");

            return result;
        }

    }
}
