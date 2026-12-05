using Cramos;
using CsvHelper.Configuration;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Plotly.NET;
using SharpLearning.Containers.Extensions;
using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TorchSharp.Utils;

namespace Cramos
{
    public static class LogBook
    {
        public const bool ENABLED = true;

        public class LogBookEntry
        {
            public string ts { get; set; }
          //  public long ms { get; set; }
            public double price { get; set; } = double.NaN;
            public double prediction { get; set; } = double.NaN;
            public double probability { get; set; } = double.NaN;
            public string clientorder { get; set; } = null;
            public string exchangeorder { get; set; } = null;
            public int exchangeOrderCount { get; set; } = 0;
            public double pnl { get; set; } = double.NaN;
            public double fees { get; set; } = double.NaN;

            public bool writeWorthy() =>  (double.IsNaN(pnl) == false   || clientorder != null || exchangeorder != null);
        }

        public const bool WRITE_ONLY_WHEN_ORDERS_OPEN = true;
        
        private static FileWriter writer = null;
        public static LogBookEntry entry = new LogBookEntry();
        private static double lastPrice = double.NaN;

        public static void setPrice(double price)
        {
            entry.price = price;
        }


        public static bool isEnabled() => writer != null;

        public static void Enable()
        {
            writer = new FileWriter(Cramos.get(), Cramos.get().mod<Storage>().getLocationFor("notebooks", "LogBook.csv", "tmp"), FileWriter.FORMAT.CSV, 1, true);
            writer.start();
        }


        public static void addExchFeedback(string pT)
        {
            entry.exchangeorder = entry.exchangeorder == null ? pT : entry.exchangeorder+"\n" + pT;
        }
        public static void trigger(DateTimeOffset pTime)
        {
            if (writer == null)
                return;

            entry.ts = pTime.ms();
            if (entry.writeWorthy() || (entry.exchangeOrderCount>0 && double.IsNaN(lastPrice)==false && double.IsNaN(entry.price)==false && lastPrice!=entry.price)) {
                lastPrice = entry.price;
                writer.enqueue(entry);
                entry = new LogBookEntry();
            }             
        } 
    }
}
