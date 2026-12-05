using CsvHelper;
using CsvHelper.Configuration;
using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class FeatureWriter
    { 
        public FeatureWriter()
        {
      
        }

        private string elaboratePath(Fabric.Pad pPad)
        {

            var filename = pPad.parms.output ?? "data";

            if (filename.ToLower() == "true")
                filename = "run"+pPad.id;

            if (pPad.parms.model != null && pPad.parms.model.Length > 0)
                return "Models" + Path.DirectorySeparatorChar + pPad.parms.model + Path.DirectorySeparatorChar + (filename ?? "data_"+pPad.id);

            if (pPad.parms.strategy != null && pPad.parms.strategy.Length > 0)
                return "Strategies" + Path.DirectorySeparatorChar + pPad.parms.strategy + Path.DirectorySeparatorChar + (filename ?? "data_"+pPad.id);

            return "tmp" + Path.DirectorySeparatorChar + "data_"+pPad.id;
        }


        public bool writeInventory(Fabric.Pad pPad)
        {

            if (pPad == null)
                return false;

            int saved = 0;
            string inventoryFile = null;             
            var description = "";

            var inventory = new List<Fabric.Pad>() { pPad};

            foreach (var job in inventory)
            {
                var matrix = new Matrix(25);

                var name = this.elaboratePath(job);

                //var name = (job.parameters.model ?? job.parameters.strategy) + Path );

                //name += job.signature;

                var filePrefix = name;

                inventoryFile = Cramos.get().mod<Storage>().getLocationFor("notebooks", name + "_desc.txt", "files");

              
                var header = ("#".PadLeft(160, '#') + "\n\nFile:" + filePrefix + "\n\n" + pPad.parms.dumpContext(true, false, null, false)).Replace("\n", "\n##   ") + "\n" + "#".PadLeft(160, '#') + "\n";

                this.write(job, filePrefix, true, header);
            

                description += matrix.printVertical();
            }
            /*

            if (saved > 0)
            {
                if (File.Exists(inventoryFile))
                    File.Delete(inventoryFile);

                File.AppendAllText(inventoryFile, description);
            }*/
 
            return true;
        }

        public void write(Fabric.Pad pPad, string pLabel, bool pWithSample = true, string pHeader = null)
        {
            writeOutDataset(pPad, pLabel, "_sample", false, Settings.FEATURE_DATASET_SAMPLE_SIZE, pHeader);
            pPad.csvfile = writeOutDataset(pPad, pLabel, null, Settings.COMPRESS_DATASETS, long.MaxValue, pHeader);
        }

        private string writeOutDataset(Fabric.Pad pPad, string pLabel, string pPostfix, bool pCompress, long pEntries = long.MaxValue, string pHeader = null)
        {
            long entries = 0;

            using (var c = crono.start("CSVWriter"))
            {
                var label = pLabel.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar) ?? "Experiment-" + pPad.id;

                label = label.Replace(".csv", "");

                var location = Cramos.get().mod<Storage>().getLocationFor("notebooks", label + (pPostfix ?? "") + ".csv" + (pCompress ? ".gz" : ""), "files");

                if (Directory.Exists(Path.GetDirectoryName(location)) == false)
                {
                    Log.debug("FEATURES", "Creating new directory for file (" + location + ")");
                    Directory.CreateDirectory(location);
                }

                if (File.Exists(location))
                    File.Delete(location);

                Log.info("LOADER", "Writing Features to (" + location + ")");

                var columns = 1;


                using (FileStream outFile = File.Create(location))
                {
                    using (Stream compress = pCompress ? new GZipStream(outFile, CompressionMode.Compress) : outFile)
                    using (TextWriter writer = new StreamWriter(compress))
                    {
                        var config = new CsvConfiguration(System.Globalization.CultureInfo.InvariantCulture)
                        {
                            Delimiter = ",",
                        };


                        var csv = new CsvWriter(writer, config);
                        var assets = Cramos.get().getAssets();

                        if (pHeader != null && Settings.WRITE_CSV_COMMENTS)
                            csv.WriteComment(pHeader);

                        csv.WriteField("seq");
                        csv.WriteField("Asset");
                        csv.WriteField("DateTime");
                        csv.WriteField("Price");
                        csv.WriteField("TickedPrice");
                        csv.WriteField("TickedVol");
                        csv.WriteField("Label");
                        csv.WriteField("Gain");
                        csv.WriteField("duration");
                        csv.WriteField("Crossovers");
                        csv.WriteField("DrawDown");
                        csv.WriteField("DrawUp");

                        csv.WriteField("prediction");
                        csv.WriteField("certainty");
                        csv.WriteField("cerror");

                        if (pPad.model.optionals != null)
                        {
                            foreach (var name in pPad.model.optionals.Keys)
                            {
                                columns++;
                                csv.WriteField(name);
                            }
                        }

                        for (var i = 0; i < pPad.dataset.names.Length; i++)
                        {
                            columns++;
                            csv.WriteField(pPad.dataset.names[i]);
                        }

                        csv.NextRecord();

                        for (var k = 0; k < pPad.dataset?.Count; k++)
                        {
                            ref DataPoint dp = ref pPad.dataset.datapoints.get(k);

                            csv.WriteField(dp.sequence);
                            csv.WriteField(assets.get(dp.asset).fqsymbol);
                            csv.WriteField(dp.ts.R(true, true, true));
                            csv.WriteField(dp.price);
                            csv.WriteField(dp.tickedprice);
                            csv.WriteField(dp.tickedvolume);
                            csv.WriteField(dp.label.label);
                            csv.WriteField(dp.label.gain);
                            csv.WriteField(dp.label.duration);
                            csv.WriteField(dp.label.crossovers);
                            csv.WriteField(dp.label.drawdown);
                            csv.WriteField(dp.label.drawup);

                            csv.WriteField(dp.label.prediction);
                            csv.WriteField(dp.label.certainty);
                            csv.WriteField(dp.label.cerror);

/*                            for (var i = 0; i < dp.optionals.Length; i++)
                                csv.WriteField(dp.optionals[i]);

                            for (var i = 0; i < dp.Features.Length; i++)
                                csv.WriteField(dp.Features[i]);
*/
                            csv.NextRecord();

                            if (++entries > pEntries)
                                break;

                        }
                    }
                    Log.info("LOADER", "Took (" + c.getPrettyRuntime() + ") to write (" + pPad.dataset?.Count.R() + ") datapoints with (" + columns + ") columns to (" + location + ")");                }


                return location;
            }
        }
    }
}
