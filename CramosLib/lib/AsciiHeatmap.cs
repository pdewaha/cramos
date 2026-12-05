using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Microsoft.FSharp.Core.ByRefKinds;

namespace Cramos
{

    public static class AsciiHeatmap
    {


        /// <summary>
        /// Maps a normalized success value (in [0,1]) to an ASCII symbol.
        /// The thresholds are:
        ///   [0, 1/6)   -> '.'
        ///   [1/6, 2/6) -> '-'
        ///   [2/6, 3/6) -> '='
        ///   [3/6, 4/6) -> '*'
        ///   [4/6, 5/6) -> '#'
        ///   [5/6, 1]   -> '@'
        /// </summary>
        private static char GetSymbol(double normalizedSuccess)
        {

          
            if (normalizedSuccess < 1.0 / 6d) return ' ';
            else if (normalizedSuccess < 2.0 / 6d) return '.';
            else if (normalizedSuccess < 3.0 / 6d) return '=';
            else if (normalizedSuccess < 4.0 / 6d) return '*';
            else if (normalizedSuccess < 5.0 / 6d) return '#';
            else return '@';
        }

        /// <summary>
        /// Optionally wraps the symbol with ANSI color codes.
        /// Color mapping:
        ///   '.' -> Blue
        ///   '-' -> Cyan
        ///   '=' -> Green
        ///   '*' -> Yellow
        ///   '#' -> Magenta
        ///   '@' -> Red
        /// </summary>
        private static string GetColoredSymbol(char symbol, bool useColor)
        {
            if (!useColor)
                return symbol.ToString();

            // ANSI escape codes for colors.
            string colorCode = symbol switch
            {
                '.' => "\x1b[34m", // Blue
                '-' => "\x1b[36m", // Cyan
                '=' => "\x1b[32m", // Green
                '*' => "\x1b[33m", // Yellow
                '#' => "\x1b[35m", // Magenta
                '@' => "\x1b[31m", // Red
                _ => ""
            };

            string resetCode = "\x1b[0m";
            return $"{colorCode}{symbol}{resetCode}";
        }

        /// <summary>
        /// Represents an entry in the heatmap.
        /// </summary>
        private class HeatmapEntry
        {
            public char Symbol { get; set; }
            // This stores the normalized success value (in [0,1]) for comparison.
            public double NormalizedSuccess { get; set; }
        }

        /// <summary>
        /// Generates an ASCII heatmap from the provided data.
        /// </summary>
        /// <param name="data">
        /// A list of (measurement, success) tuples.
        /// Measurements or success values that are NaN are filtered out.
        /// </param>
        /// <param name="barWidth">Width of the ASCII bar.</param>
        /// <param name="useColor">
        /// If true, ANSI colors are applied to the symbols (if the terminal supports them).
        /// </param>
        public static void GenerateHeatmap(List<(double measurement, double success)> data, string pPrefix, int barWidth =70, bool useColor = false)
        {
            // Filter out data points with NaN in measurement or success.
            var filteredData = data
                .Where(item => !double.IsNaN(item.measurement) && !double.IsNaN(item.success))
                .ToList();

            if (!filteredData.Any())
            {
                Log.console("No valid measurements to display.");
                return;
            }

            // Calculate the range for measurements.
            double minMeasurement = filteredData.Min(item => item.measurement);
            double maxMeasurement = filteredData.Max(item => item.measurement);

            // Calculate the range for success values (raw values).
            double minSuccess = filteredData.Min(item => double.IsRealNumber(item.success) && double.IsFinite(item.success) ? item.success : 0);
            double maxSuccess = filteredData.Max(item => item.success);

            // Log the measurement range and the raw success range.

            //Log.console($"Measurement Range: {minMeasurement} to {maxMeasurement}");
          //  Log.console($"Success Range (raw): {minSuccess} to {maxSuccess}");

            // Prepare the heatmap array.
            HeatmapEntry[] heatmap = new HeatmapEntry[barWidth];

            // If all measurements are the same, place the symbol in the center.
            if (minMeasurement == maxMeasurement)
            {
                int center = barWidth / 2;
                // For normalization, if all success values are equal, use 1.
                double rawSuccess = filteredData.First().success;
                double normalizedSuccess = (maxSuccess == minSuccess) ? 1.0 : (rawSuccess - minSuccess) / (maxSuccess - minSuccess);
                char symbol = GetSymbol(normalizedSuccess);
                heatmap[center] = new HeatmapEntry { Symbol = symbol, NormalizedSuccess = normalizedSuccess };
            }
            else
            {
                // Map each measurement to a proportional position along the bar.
                foreach (var (measurement, success) in filteredData)
                {

                    // Normalize the success value into the [0, 1] range.
                    double normalizedSuccess = (maxSuccess == minSuccess) ? 1.0 : (success - minSuccess) / (maxSuccess - minSuccess);

//                    Log.console(normalizedSuccess.ToString());

                    // Compute the proportional position along the measurement range.
                    int pos = (int)((measurement - minMeasurement) / (maxMeasurement - minMeasurement) * (barWidth - 1));
                    char symbol = GetSymbol(normalizedSuccess);


                    // For overlapping values, keep the one with the higher normalized success.
                    if (heatmap[pos] == null || normalizedSuccess > heatmap[pos].NormalizedSuccess)
                    {
                        heatmap[pos] = new HeatmapEntry { Symbol = symbol, NormalizedSuccess = normalizedSuccess };
                    }
                }
            }

            // Build and output the heatmap string.
            string heatmapStr = "";
            for (int i = 0; i < barWidth; i++)
            {
                if (heatmap[i] == null)
                    heatmapStr += " "; // Use a space if no measurement maps to this position.
                else
                    heatmapStr += GetColoredSymbol(heatmap[i].Symbol, useColor);
            }

            Log.console((pPrefix + "> ").PadRight(15) + (minMeasurement.R(4).PadRight(14)) + "[" + heatmapStr + "] " + maxMeasurement.R(4));
            //Log.console(heatmapStr);
        }
    }
}
