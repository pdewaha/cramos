using Cramos.Framework.DataCompiler;
using CryptoExchange.Net;
using Databento.Client.Dbn;
using Databento.Client.Models;
using MathNet.Numerics.Differentiation;
using MathNet.Numerics.Statistics;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Toolkit.HighPerformance;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;
using Tensorflow;
using Tensorflow.Keras;

namespace Cramos
{
    public class DataFileHelper
    {

        async public static Task<DataFile> fromDBN(Asset pAsset, string pFile)
        {

            if (File.Exists(pFile) == false)
                return null;

            var df = new DataFile();

            using var reader = new DbnFileReader(pFile);

            var metadata = reader.GetMetadata();

            Log.console($"Dataset: {metadata.Dataset}, Schema: {metadata.Schema}");

            // This map handles the resolution of IDs to Symbols across the file's time range
            var symbolMap = metadata.Symbols.ToList();
            var t = metadata.Mappings.ToList();
/*
            Log.console("File Metadata:");
            Log.console($"  Version: {metadata.Version}");
            Log.console($"  Dataset: {metadata.Dataset}");
            Log.console($"  Schema: {metadata.Schema}");
            Log.console($"  Limit: {metadata.Limit}");
            Log.console($"  Stype In: {metadata.StypeIn}");
            Log.console($"  Stype Out: {metadata.StypeOut}");
            Log.console($"  Ts Out: {metadata.TsOut}");
            Log.console($"  Symbol Cstr Len: {metadata.SymbolCstrLen}");
            Log.console($"  Symbol Count: {metadata.Symbols.Count}");
            Log.console($"  Symbols: {string.Join(", ", metadata.Symbols)}");*/
            // 4. Stream records from the file


         

            // ---------------------------------------------------------------

            df.minimum = DateTimeOffset.FromUnixTimeMilliseconds(metadata.Start / 1_000_000);
            df.maximum = DateTimeOffset.FromUnixTimeMilliseconds(metadata.End / 1_000_000);

            df.exus = new List<EXU>();
            df.asset = pAsset.id;
            df.created = DateTimeOffset.UtcNow;
            df.datetime = df.minimum.Value.Date;
            df.sequence = Utils.generateSequenceBase(df.datetime, false);

            // ---------------------------------------------------------------
           
            await foreach (var r in reader.ReadRecordsAsync())
            {
                EXU e = null;

                if (r is StatMessage sdm)
                    e = DBNTranslator.fromStatisticsMessage(pAsset, sdm);                

                if (r is StatusMessage sm)
                    e = DBNTranslator.fromStatusMessage(pAsset, sm);

                if (r is MboMessage mbo)
                    e = DBNTranslator.fromMBOMessage(pAsset, mbo);
                
                if (e!=null)
                    df.exus.Add(e);
            } 

            return df;
        }
      
    }
}
