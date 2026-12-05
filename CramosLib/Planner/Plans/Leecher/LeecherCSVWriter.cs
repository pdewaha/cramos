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
    public class LeecherCSVWriter
    {
 
        public static int DATASET_DEPRECATION_IN_DAYS = 4;


        public static void compress()
        {
            if (Cramos.Now().Hour==0 && Cramos.Now().Minute < 15)
                return;

            var files = Cramos.get().mod<Storage>().getFilesRecursive(Settings.IMPORT_FOLDER_NAME, ".csv");
            var repoPrefix = Cramos.get().mod<Storage>().getLocationFor(Settings.STORAGE_FILE_LOCATION, "", null);
            var importPrefix = Cramos.get().mod<Storage>().getLocationFor(Settings.IMPORT_FOLDER_NAME, "", null);

            var count = 0;
            foreach (var file in files)
            {
                if (Path.GetFileName(file).StartsWith(Cramos.Now().ToString("yyyy-MM-dd")))
                    continue;

                if (file.EndsWith(".gz"))
                    continue;

                var target = file.Replace(importPrefix, repoPrefix) + ".gz";

                Directory.CreateDirectory(Path.GetDirectoryName(target));
                GZip.CompressFile(file, target);
                //File.WriteAllBytes(target, Utils.compress(File.ReadAllBytes(file)));

                var targetSize = Utils.GetFileSize(target);
                if (targetSize > 0)
                    File.Delete(file);

                Log.debug("LEECHER", "Compressing CSV file (" + file + ") with resulting size (" + Utils.memPretty(targetSize) + ")");

                count++;
            }

            Log.info("Leecher", "Finished compress (" + count + ") files");
        }

         
        public static void commit(IEnumerable<TardisCSVEntry> pPayload)
        {

            if (pPayload.Contains(null))
                Log.warning("LEECHER", "CSVEntry contained null elements");

            var what = pPayload.Where(x=>x!=null).GroupBy(x => new { x.exchange, x.symbol, x.GetType().Name });

            int count = 0;

            foreach (var items in what)
            {
                count += items.Count();

                if (items.Key.Name == typeof(TardisCSVLiquidations).Name)
                    write(items.Key.exchange, items.Key.symbol, "liquidations", items.Cast<TardisCSVLiquidations>().ToList());

                if (items.Key.Name == typeof(TardisCSVDerivativeTicker).Name)
                    write(items.Key.exchange, items.Key.symbol, "derivative_ticker", items.Cast<TardisCSVDerivativeTicker>().ToList());

                if (items.Key.Name == typeof(TardisCSVOrderbook).Name)
                    write(items.Key.exchange, items.Key.symbol, "incremental_book_L2", items.Cast<TardisCSVOrderbook>().ToList());

                if (items.Key.Name == typeof(TardisCSVQuotes).Name)
                    write(items.Key.exchange, items.Key.symbol, "quotes", items.Cast<TardisCSVQuotes>().ToList());

                if (items.Key.Name == typeof(TardisCSVTrades).Name)
                    write(items.Key.exchange, items.Key.symbol, "trades", items.Cast<TardisCSVTrades>().ToList());

                if (items.Key.Name == typeof(TardisCSVDisconnect).Name)
                    write(items.Key.exchange, items.Key.symbol, "disconnects", items.Cast<TardisCSVDisconnect>().ToList());
            }
 
            Log.info("Leecher", "Committed (" + pPayload.Count() + ") datapoints for (" + pPayload.DistinctBy(x => x.symbol + "@" + x.exchange).Count() + ") assets on exchanges (" + pPayload.Select(x => x.exchange).Distinct().limit(99) + ")");
        }


        private static bool write<T>(string pExchange, string pSymbol, string pType, List<T> pDataPoints) where T : TardisCSVEntry
        {
            foreach (var items in pDataPoints.GroupBy(x => x.getLocalTimestamp().UtcDateTime))
            {
                var path = Repo.pathFor(pExchange, pSymbol, items.Key, pType, Settings.IMPORT_FOLDER_NAME);

                if (path.EndsWith(".gz"))
                    path = path.Substring(0, path.Length - 3);

                var isNew = File.Exists(path) == false;

                using (var writer = new StreamWriter(path, isNew == false))
                using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture))
                {
                    if (isNew)
                    {
                        csv.WriteHeader<T>();
                        csv.NextRecord();
                    }

                    foreach (var record in items)
                    {
                        csv.WriteRecord(record);
                        csv.NextRecord();
                    }
                }

            }


            return true;
        }

          
        public static string getFilename(Asset pAsset, DateTimeOffset pDay)
        {
            return pAsset.getFQSymbol(true) + "_" + pDay.ToString("yyyy_MM_dd") + ".exus";
        }

       
    }
}
