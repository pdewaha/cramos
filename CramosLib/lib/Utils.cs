using Databento.Client.Dbn;
using MathNet.Numerics.Statistics;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Net.Mail;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.X86;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using static Plotly.NET.StyleParam.LinearAxisId;

namespace Cramos
{

    public static class Utils
    {
        private const string SymbolAlphabet = " 0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-.";

        public static int enumCount<T>()
        {
            return Enum.GetValues(typeof(T)).Length;
        }

        public static string decodeTickerSymbol(ulong symbolEncoded)
        {
            if (symbolEncoded == 0) return string.Empty;

            char[] chars = new char[12];
            ulong temp = symbolEncoded;
            for (int i = 11; i >= 0; i--)
            {
                chars[i] = SymbolAlphabet[(int)(temp % 38)];
                temp /= 38;
            }

            return new string(chars).Trim(' ');
        }

        /// <summary>
        /// Encodes up to 12 characters into a ulong using Base-38.
        /// </summary>
        public static ulong encodeTickerSymbol(string value)
        {
            if (string.IsNullOrEmpty(value)) { return 0; }

            string val = value.ToUpper();
            ulong result = 0;
            int count = 0;

            foreach (char c in val)
            {
                if (count >= 12) break;

                int index = 0; // Default to space if char not found
                for (int i = 0; i < SymbolAlphabet.Length; i++)
                {
                    if (SymbolAlphabet[i] == c)
                    {
                        index = i;
                        break;
                    }
                }

                result = (result * 38) + (ulong)index;
                count++;
            }

            // Pad out to 12 digits to ensure projection consistency
            while (count < 12)
            {
                result *= 38;
                count++;
            }

            return result;
        }
        public static long FloorToMidnightUtc(long nanosecondsSinceEpoch)
        {
            const long NanosPerSecond = 1_000_000_000L;
            const long SecondsPerDay = 86_400L;
            const long NanosPerDay = SecondsPerDay * NanosPerSecond;

            // Floor to start of the day
            return (nanosecondsSinceEpoch / NanosPerDay) * NanosPerDay;
        }

        public static bool differentSlot(long a, long b, int resolution) => Utils.getIndexByNanos(a, resolution) != Utils.getIndexByNanos(b, resolution);

        public static long Fnv1a64Hash(string input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));

            const ulong offsetBasis = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;

            ulong hash = offsetBasis;
            byte[] data = Encoding.UTF8.GetBytes(input);

            for (int i = 0; i < data.Length; i++)
            {
                hash ^= data[i];
                hash *= prime;
            }

            // If you want only non-negative longs, mask off the sign bit:
            // return (long)(hash & 0x7FFF_FFFF_FFFF_FFFFUL);

            return unchecked((long)hash);
        }
        public static void ReverseArray<T>(T[] array)
        {
            int left = 0, right = array.Length - 1;
            while (left < right)
            {
                (array[left], array[right]) = (array[right], array[left]); // Swap elements
                left++;
                right--;
            }
        }

        public static bool AllNumbersAreIntegers(params double[] numbers)
        {
           
            foreach (double number in numbers)
            {
                if (number % 1 != 0)
                    return false;
            }

            return true;
        }

        public static string printArray<T>(object[] v)
        {
            if (v == null)
                return "NULL";

            return "["+String.Join(',', v as T[]) + "]";
        }

        public static DateTimeOffset FromNanos(this long nanoseconds)
        {
            // 1 tick = 100 nanoseconds
            // We divide by 100 to get the number of ticks
            long ticks = nanoseconds / 100;

            // UnixEpoch starts at 00:00:00 UTC on Jan 1, 1970
            return DateTimeOffset.UnixEpoch.AddTicks(ticks);
        }

        private static Random rng = new Random();
      
            public static void Merge<TKey, TValue>(this Dictionary<TKey, TValue> me, Dictionary<TKey, TValue> merge)
            {
                foreach (var item in merge)
                {
                    me[item.Key] = item.Value;
                }
            }
        public static bool EqualsDirection(this double p, double d)
        {            
            return (double.IsNaN(p) && double.IsNaN(d)) ||(p > 0 && d > 0) || (p < 0 && d < 0);
        }

        public static double[] GenerateInterpolatedValues(double min, double max, int steps)
        {
            if (steps <= 0)
            {
                throw new ArgumentException("Steps must be a positive integer.", nameof(steps));
            }

            double[] result = new double[steps];

            // If only one step is provided, return the min value.
            if (steps == 1)
            {
                result[0] = min;
            }
            else
            {
                // Calculate the interval between each step.
                double interval = (max - min) / (steps - 1);

                for (int i = 0; i < steps; i++)
                {
                    result[i] = min + interval * i;
                }
            }

            return result;
        }

        public static float toUnit(this float p)
        {

            if (float.IsNaN(p))
                return p;

            if (p > 0)
                return 1;
            if (p < 0)
                return -1;

            return 0;
        }


        public static double toUnit(this double p)
        {

            if (double.IsNaN(p))
                return p;

            if (p > 0)
                return 1;
            if (p < 0)
                return -1;

            return 0;
        }


        public static double zscore(double pMean, double pStDev, double pProbe)
        {
            return pStDev==0 ? Double.NaN : (pProbe - pMean) / pStDev;

        }
        public static double zscore(this MovingStatistics pS, double pProbe)
        {
            return pS.StandardDeviation==0 ? double.NaN : (pProbe - pS.Mean) / pS.StandardDeviation;
        }


        public static bool IsDerivedFromGenericParent(this Type type, Type parentType)
        {
            if (type.IsClass == false)
                return false;

            if (!parentType.IsGenericType)
            {
                throw new ArgumentException("type must be generic", "parentType");
            }
            if (type == null || type == typeof(object))
            {
                return false;
            }
            if (type.IsGenericType && type.GetGenericTypeDefinition() == parentType)
            {
                return true;
            }
            return type.BaseType.IsDerivedFromGenericParent(parentType)
                || type.GetInterfaces().Any(t => t.IsDerivedFromGenericParent(parentType));
        }

        public static string Truncate(this string value, int length)
                => (value != null && value.Length > length) ? value.Substring(0, length) : value;

        public static IEnumerable<T> DequeueAvailable<T>(this Queue<T> queue)
        {
            for (int i = 0; i < queue.Count; i++)
            {
                yield return queue.Dequeue();
            }
        }

        public static void Shuffle<T>(this IList<T> list)
        {
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = rng.Next(n + 1);
                T value = list[k];
                list[k] = list[n];
                list[n] = value;
            }
        }
        public static long GetFileSize(string FilePath)
        {
            if (File.Exists(FilePath))
            {
                return new FileInfo(FilePath).Length;
            }
            return 0;
        }
        public static bool isGZipped(string pFilePath)
        {
            if (GetFileSize(pFilePath) < 2)
                return false;

            using (FileStream fsSource = new FileStream(pFilePath, FileMode.Open, FileAccess.Read))
            {
                var buffer = new byte[2];

                if (fsSource.Read(buffer, 0, 2) != 2 || buffer[0] != 31 || buffer[1] != 139)
                    return false;
            }

            return true;
        }

        public static bool isDBN(string pFilePath, bool pDeepCheck=false)
        {
            if (File.Exists(pFilePath) == false)
                return false;

            if (GetFileSize(pFilePath) < 2)
                return false;

            using (FileStream fsSource = new FileStream(pFilePath, FileMode.Open, FileAccess.Read))
            {
                var buffer = new byte[16];

                if (fsSource.Read(buffer, 0, 16) != 16 || buffer[0] != 40 || buffer[1] != 181 || buffer[2] != 47 || buffer[3] != 253)
                    return false;
            }

            if (pDeepCheck)
            {
                try
                {
                    using var reader = new DbnFileReader(pFilePath);
                } catch (Exception ex)
                {
                    Log.error("isDB", "Failed DBN test with exception ("+ex.Message+")");
                }
            }

            return true;
        }


        // slow
        public static List<Type> getClassesFor<T>() where T : class
        {
            var result = new List<Type>();


            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var assembly in assemblies)
            {
                result.AddRange(assembly.GetTypes());
            }

            //var t = result.Where(x => x.Name.StartsWith("MicroMetricTrendModel")).First();
            //.IsSubclassOf(typeof(T));

            return result.Where(t => t.IsSubclassOf(typeof(T)) || (typeof(T).IsInterface && typeof(T).IsAssignableFrom(t)) || (typeof(T).IsGenericType && t.IsDerivedFromGenericParent(typeof(T)))).ToList();
        }
        /*
        public static Measures sample(this IEnumerable<double> pSeries)
        {
            return Measures.from(null, pSeries);
        }*/
        public static int FindIndex<T>(this IEnumerable<T> items, Func<T, bool> predicate)
        {
            if (items == null) throw new ArgumentNullException("items");
            if (predicate == null) throw new ArgumentNullException("predicate");

            int retVal = 0;
            foreach (var item in items)
            {
                if (predicate(item)) return retVal;
                retVal++;
            }
            return -1;
        }

        public static void printAnalysis<T>(IEnumerable<T> pData, Func<T, object> pSelector)
        {
            foreach (var item in analyze<T>(pData, pSelector))
            {
                Log.console(item.Key + "\t" + item.Value.R());
            }
        }

        public static Dictionary<string, int> analyze<T>(IEnumerable<T> pData, Func<T, object> pSelector)
        {
            var result = new Dictionary<string, int>();

            foreach (var line in pData.GroupBy(info => pSelector(info))
                            .Select(group => new
                            {
                                Metric = group.Key,
                                Count = group.Count()
                            })
                            .OrderBy(x => x.Metric))
            {

                result.Add(line.Metric.ToString(), line.Count);
            }

            return result;
        }
        public static IEnumerable<Enum> getActiveFlags(this Enum e)
        {
            return Enum.GetValues(e.GetType()).Cast<Enum>().Where(e.HasFlag);
        }

        public static IEnumerable<T> getActiveFlags<T>(this Enum e)
        {
            return Enum.GetValues(e.GetType()).Cast<Enum>().Where(e.HasFlag).Cast<T>();
        }

        public static List<EXU> mergeSort(List<EXU> p1, List<EXU> p2)
        {
            int j = 0;
            int k = 0;

            if (p1 == null)
                return p2;

            if (p2 == null)
                return p1;

            int ss1 = p1.Count;
            int ss2 = p2.Count;
            int len = ss1 + ss2;

            try
            {
                var result = new EXU[len];

                for (int i = 0; i < len; i++)
                {

                    if (k < ss2 && j < ss1)
                    {
                        if (p1[j].clientTS < p2[k].clientTS)
                            result[i] = p1[j++];
                        else
                            result[i] = p2[k++];
                        continue;
                    }

                    if (j < ss1)
                    {
                        result[i] = p1[j++];
                        continue;
                    }


                    if (k < ss2)
                    {
                        result[i] = p2[k++];
                        continue;
                    }

                }

                return new List<EXU>(result);
            }
            catch (Exception e)
            {
                var halt = true;
            }

            return null;
        }
        /*
        public Dictionary<T, string> getEnumNames<T>(Enum pEnum)
        {
            var result = new Dictionary<T, string>();
            foreach (var e in Enum.GetValues(pEnum))
            {

            }

            return result;
        }*/

        public static string findError(this List<EXU> pEXUs)
        {
            //         var total = pEXUs.Take(100).Select(x => x.getType()+ " "+x.getArrivalTime().ms()).ToList();
            for (var i = 0; i < pEXUs.Count - 1; i++)
            {
                ///                Log.console(pEXUs[i].id+"\t"+pEXUs[i].datetime.ms() + " " + pEXUs[i].type);

                if (pEXUs[i].clientTS > pEXUs[i + 1].clientTS)
                    return "Couldn't materialize broken exus time order, at (" + pEXUs[i + 1].clientTS.nanos() + " of type (" + pEXUs[i + 1].type + ") with id (" + pEXUs[i + 1].id + ")";
            }

            return null;
        }
        public static long ToNanos(this DateTimeOffset dto)
        {
            // Subtracting the Unix Epoch gives the duration since 1970-01-01
            // TotalTicks is a long.
            return (dto - DateTimeOffset.UnixEpoch).Ticks * 100;
        }
        public static double[] toParm(this double pV)
        {
            return new double[] { pV };
        }

        public static double[] toParm(this int pV)
        {
            return new double[] { (double)pV };
        }

        public static decimal sign(this decimal? pV)
        {
            if (pV.HasValue == false)
                return 0;

            return pV > 0 ? 1 : -1;
        }

        public static decimal sign(this decimal pV)
        {
            return pV > 0 ? 1 : -1;
        }


        public static double sign(this double pV)
        {
            return pV > 0 ? 1 : -1;
        }

        public static double sign(this double? pV)
        {
            if (pV.HasValue == false)
                return 0;

            return pV > 0 ? 1 : -1;
        }

        public static long generateSequenceBase(DateTimeOffset pDay, bool pShifted)
        {
            var days = (long)Math.Floor((pDay - new DateTimeOffset(2015, 1, 1, 0, 0, 0, TimeSpan.Zero)).TotalDays);

            if (pShifted == false)
                return days;

            return (((pDay.Year * 10000l) + (pDay.Month * 100)) + pDay.Day) * 100000000000l;
        }

        private static readonly DateTimeOffset UnixEpoch =
        new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public static IEnumerable<EXU> constrain(this IEnumerable<EXU> pBuffer, DateTimeOffset pStart, DateTimeOffset pStop)
        {
            return pBuffer.Where(x => x.serverDateTime < pStop).TakeWhile(x => x.serverDateTime >= pStart);
        }

        public static IEnumerable<quote> constrain(this IEnumerable<quote> pBuffer, DateTimeOffset pStart, DateTimeOffset pStop)
        {
            return pBuffer.Where(x => x.datetime < pStop).TakeWhile(x => x.datetime >= pStart);

        }
        public static int ToDelay(DateTimeOffset timestamp)
        {
            return (int)(((double)(Cramos.Now() - timestamp).Ticks) / 10d);
        }

        public static long ToUnixTimeMicroseconds(this DateTimeOffset timestamp)
        {
            TimeSpan duration = timestamp - UnixEpoch;
            // There are 10 ticks per microsecond.
            return duration.Ticks / 10;
        }
        public static T[] SubArray<T>(this T[] array, int offset, int length)
        {
            T[] result = new T[length];
            Array.Copy(array, offset, result, 0, length);
            return result;
        }
        /*
        public static void logDistribution(List<Trade> pTrades)
        {

            var distributions = new Dictionary<long, long>();

            for (var i = 0; i < pTrades.Count; i++)
            {
                var index = Utils.getIndex(pTrades[i].datetime, Candles.RES.I_1h);
                if (distributions.ContainsKey(index))
                    distributions[index]++;
                else
                    distributions[index] = 1;

            }

            foreach (var item in distributions)
                Log.console(Utils.fromUnix(item.Key).R(true).PadRight(15) + item.Value.R());


            if (pTrades.Count() == 0)
                Log.console("Empty trade buffer");
        }

        */
        async public static Task run(Action pCB)
        {

            var thread = new Thread(() =>
            {
                pCB();
            });

            thread.Start();
            await thread;

            thread.Join();
        }

        public static DateTimeOffset microsecondsToTS(long pMicros)
        {
            var seconds = (long)Math.Floor(pMicros / 1000000d);
            var microseconds = pMicros % 1000000;
            return DateTimeOffset.FromUnixTimeSeconds(seconds).AddTicks(microseconds * 10);
        }
        public static TaskAwaiter GetAwaiter(this Thread thread)
        {
            return Task.Run(async () =>
            {
                while (thread.IsAlive)
                {
                    await Task.Delay(250).ConfigureAwait(false);
                }
            }).GetAwaiter();
        }
        public static object CloneObject(this object objSource)
        {
            //step : 1 Get the type of source object and create a new instance of that type
            Type typeSource = objSource.GetType();
            object objTarget = Activator.CreateInstance(typeSource);
            //Step2 : Get all the properties of source object type
            PropertyInfo[] propertyInfo = typeSource.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            //Step : 3 Assign all source property to taget object 's properties
            foreach (PropertyInfo property in propertyInfo)
            {
                //Check whether property can be written to
                if (property.CanWrite)
                {
                    //Step : 4 check whether property type is value type, enum or string type
                    if (property.PropertyType.IsValueType || property.PropertyType.IsEnum || property.PropertyType.Equals(typeof(System.String)))
                    {
                        property.SetValue(objTarget, property.GetValue(objSource, null), null);
                    }
                    //else property type is object/complex types, so need to recursively call this method until the end of the tree is reached
                    else
                    {
                        object objPropertyValue = property.GetValue(objSource, null);
                        if (objPropertyValue == null)
                        {
                            property.SetValue(objTarget, null, null);
                        }
                        else
                        {
                            property.SetValue(objTarget, CloneObject(objPropertyValue), null);
                        }
                    }
                }
            }
            return objTarget;
        }

        public static string wrap(this string pPayload, int pMaxlength)
        {
            var result = "";

            while (pPayload.Length > pMaxlength)
            {
                result += pPayload.Substring(0, pMaxlength) + "\n";
                pPayload = pPayload.Substring(pMaxlength);
            }

            if (pPayload.Length > 0)
                result += pPayload;

            return result;
        }

        public static long[] ToIDs(this List<Asset> pAssets)
        {
            return pAssets.Select(x => x.id).ToArray();
        }

        public static string[] ToSymbols(this List<Asset> pAssets, bool pFullyQualified = true)
        {
            return pAssets.Select(x => pFullyQualified ? x.getFQSymbol() : x.symbol).ToArray();
        }

        public static (int lines, int maxlength) lines(this string pMessage)
        {
            var lines = pMessage.Split("\n");

            return (lines.Count(), lines.Max(x => x.Length));
        }
        public static string limit(this List<string> pItems, int pLimit = 99)
        {
            return pItems.ToArray().limit(pLimit);
        }

        public static string limit(this IEnumerable<string> pItems, int pLimit = 99)
        {
            return pItems.ToArray().limit(pLimit);
        }

        public static string limit(this string[] pItems, int pLimit)
        {
            var workitems = String.Join(",", pItems.Take(pLimit));
            //if (workitems.Length > pLimit)
            //         workitems = workitems.Substring(0, pLimit) + "..";

            return workitems;
        }


        static readonly string[] SizeSuffixes =
                           { "b", "KB", "MB", "GB", "TB", "PB", "EB", "ZB", "YB" };

        public static string memPretty(long value, int decimalPlaces = 1)
        {
            if (decimalPlaces < 0) { throw new ArgumentOutOfRangeException("decimalPlaces"); }
            if (value < 0) { return "-" + memPretty(-value, decimalPlaces); }
            if (value == 0) { return string.Format("{0:n" + decimalPlaces + "} bytes", 0); }

            // mag is 0 for bytes, 1 for KB, 2, for MB, etc.
            int mag = (int)Math.Log(value, 1024);

            // 1L << (mag * 10) == 2 ^ (10 * mag) 
            // [i.e. the number of bytes in the unit corresponding to mag]
            decimal adjustedSize = (decimal)value / (1L << (mag * 10));

            // make adjustment when the value is large enough that
            // it would round up to 1000 or more
            if (Math.Round(adjustedSize, decimalPlaces) >= 1000)
            {
                mag += 1;
                adjustedSize /= 1024;
            }

            return string.Format("{0:n" + decimalPlaces + "} {1}",
                adjustedSize,
                SizeSuffixes[mag]);
        }

        public static string ms(this DateTimeOffset pD)
        {
            return pD.ToString("dd/MM/yy HH:mm:ss") + " " + pD.Millisecond.ToString().PadLeft(3, '0')+" "+pD.Microsecond.ToString().PadLeft(3, '0');
        }

        public static string nanos(this long nanos)
        {
            // 1 tick = 100ns. 
            // DateTimeOffset only tracks down to 100ns (Ticks).
            var dto = DateTimeOffset.UnixEpoch.AddTicks(nanos / 100);

            // Extract the sub-tick nanoseconds (0-99)
            long subTickNanos = nanos % 100;

            // Extract the microsecond-level nanoseconds (the 'tens' and 'ones' of micros)
            // Since dto.Microsecond gives us the total micros, 
            // we can combine it with the subTickNanos for the final display.

            return $"{dto:dd/MM/yy HH:mm:ss} {dto.Millisecond:D3} {dto.Microsecond:D3} {subTickNanos:D2}";
        }

        public static string sms(this DateTimeOffset pD)
        {
            return pD.ToString("HH:mm:ss") + " " + pD.Millisecond.ToString().PadLeft(3, '0');
        }


        public static int Ago(this DateTimeOffset pD)
        {
            return (int)(Cramos.RealNow() - pD).TotalDays;
        }

        public static DateTime GetLinkerTime(this Assembly assembly, TimeZoneInfo target = null)
        {
            var filePath = assembly.Location;
            const int c_PeHeaderOffset = 60;
            const int c_LinkerTimestampOffset = 8;

            var buffer = new byte[2048];

            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                stream.Read(buffer, 0, 2048);

            var offset = BitConverter.ToInt32(buffer, c_PeHeaderOffset);
            var secondsSince1970 = BitConverter.ToInt32(buffer, offset + c_LinkerTimestampOffset);
            var epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            var linkTimeUtc = epoch.AddSeconds(secondsSince1970);

            var tz = target ?? TimeZoneInfo.Local;
            var localTime = TimeZoneInfo.ConvertTimeFromUtc(linkTimeUtc, tz);

            return localTime;
        }

        public static DateTimeOffset Tomorrow(this DateTimeOffset pDate)
        {
            return Utils.roundToDay(pDate).AddDays(1);
        }

        public static DateTimeOffset Yesterday(this DateTimeOffset pDate)
        {
            return Utils.roundToDay(pDate).AddDays(-1);
        }

        public static DateTimeOffset ToDay(this DateTimeOffset pDate)
        {
            return Utils.roundToDay(pDate);
        }


        public static bool sendMail(string pReceiver, string pSubject, string pBody)
        {
            try
            {
                MailMessage message = new MailMessage(Cramos.get().config.SMTP_USER, Cramos.get().config.TargetMail);

                message.Subject = pSubject ?? "Automated cramos mail";
                message.Body = pBody ?? "Empty body";

                SmtpClient client = new SmtpClient();

                client.EnableSsl = true;
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(Cramos.get().config.SMTP_USER, Cramos.get().config.SMTP_PASS);
                client.Host = Cramos.get().config.SMTP_HOST;
                client.Port = Cramos.get().config.SMTP_PORT;
                //                client.DeliveryFormat = Smt
                client.DeliveryMethod = SmtpDeliveryMethod.Network;

                client.Send(message);
            }
            catch (Exception ex)
            {
                Log.error("SENDMAIL", "Exception (" + ex.Message + ")", ex);
            }

            return true;
        }


        public static (bool success, string output) runCommand(string pCommand, string pArgs)
        {

            //Log.console("Executing command (" + pCommand + " " + pArgs + ")");

            Process cmd = new Process();
            cmd.StartInfo.FileName = pCommand;

            cmd.StartInfo.RedirectStandardInput = true;
            cmd.StartInfo.RedirectStandardOutput = true;
            cmd.StartInfo.RedirectStandardError = true;
            cmd.StartInfo.CreateNoWindow = true;
            cmd.StartInfo.UseShellExecute = false;
            cmd.StartInfo.Arguments = pArgs;
            cmd.Start();
            cmd.WaitForExit();

            //Log.console();
            var text = cmd.StandardOutput.ReadToEnd();
            var errorContent = cmd.StandardError.ReadToEnd();

            if (errorContent != null && errorContent.Trim().Length > 0)
                text += "ERROR: " + errorContent;

            if (cmd.ExitCode != 0)
                Log.error("UTILS", text);

            return (cmd.ExitCode == 0, text);
        }

        public static MemoryStream ConvertToBase64(this Stream stream)
        {
            byte[] bytes;
            using (var memoryStream = new MemoryStream())
            {
                stream.CopyTo(memoryStream);
                bytes = memoryStream.ToArray();
            }

            string base64 = Convert.ToBase64String(bytes);
            return new MemoryStream(Encoding.UTF8.GetBytes(base64));
        }

        public static string Describe(this Dictionary<string, string> pData)
        {
            if (pData == null)
                return "<empty>";

            var output = "";
            foreach (var item in pData)
                output += item.Key + ": " + item.Value + "\t";

            return output;
        }

        public static string Describe(this Dictionary<string, double> pData)
        {
            return Describe(pData.ToDictionary(x => x.Key, x => x.Value.ToString()));
        }

        public static string extractProperty(Expression<Func<Params, object>> pE)
        {
            var expr = (MemberExpression)pE.Body;
            var prop = (PropertyInfo)expr.Member;

            return prop.Name;

        }
        public static double[] clone(this double[] pA)
        {
            if (pA == null)
                return null;

            var result = new double[pA.Length];

            Array.Copy(pA, result, pA.Length);

            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Same(this double[] pA, double[] pB)
        {
            if (pA == null && pB == null)
                return true;

            if ((pA == null && pB != null) || (pA != null && pB == null) || (pA.Length != pB.Length))
                return false;

            for (var i = 0; i < pA.Length; i++)
                if (pA[i] != pB[i])
                    return false;

            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool isValid(this float pV)
        {
            return float.IsNaN(pV) == false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool isValid(this double pV)
        {
            return double.IsNaN(pV) == false;
        }

        public static ArraySlice2D<T> Slice<T>(this T[,] arr, int firstDimension)
        {
            return new ArraySlice2D<T>(arr, firstDimension);
        }
        public static double[] ToDouble(this string[] pOriginal)
        {
            return pOriginal.Select(x=>double.Parse(x)).ToArray();
        }
        public static double ToDouble(this int? pOriginal)
        {
            return pOriginal.HasValue ? pOriginal.Value : Double.NaN;
        }

        public static double?[] resizeTo(this double?[] pOriginal, int pLen)
        {
            var result = new double?[pLen];
            for (int i = 0; i < pOriginal.Length; i++)
                result[i] = pOriginal[i];

            return result;
        }

        public static float[] resizeTo(this float[] pOriginal, int pLen)
        {
            var result = new float[pLen];
            for (int i = 0; i < pOriginal.Length; i++)
                result[i] = pOriginal[i];

            return result;
        }

        public static string LogPad(this string pMessage)
        {
            return pMessage.PadRight((int)((Math.Ceiling(pMessage.Length / 10d) * 10d) + 00d));
        }
        public static DateTimeOffset? Max(DateTimeOffset? pA, DateTimeOffset? pB)
        {
            if (pA.HasValue == false)
                return pB;

            if (pB.HasValue == false)
                return pA;

            return pA > pB ? pA : pB;
        }

        public static DateTimeOffset? Min(params DateTimeOffset?[] pDates)
        {
            var result = pDates.Where(x => x != null).OrderBy(x => x);

            return result.Count() > 0 ? result.First() : null;
        }
        /*
        public static DateTimeOffset? Min(DateTimeOffset? pA, DateTimeOffset? pB)
        {
            if (pA.HasValue == false)
                return pB;

            if (pB.HasValue == false)
                return pA;

            return pA > pB ? pB : pA;
        }
        */
        public static T[] Merge<T>(this T[] pA1, T[] pA2)
        {
            var result = new List<T>(pA1);
            result.AddRange(pA2);
            return result.ToArray();
        }

        public static decimal?[] clone(this decimal?[] pD)
        {
            return new List<decimal?>(pD).ToArray();
        }

        public static bool isDecimal(this string pString)
        {
            return Decimal.TryParse(pString, out decimal d);

            /*   var regex = new Regex("^([+-]?(?=\\.\\d|\\d)(?:\\d+)?(?:\\.?\\d*))(?:[eE]([+-]?\\d+))?$", RegexOptions.IgnoreCase);
               return regex.IsMatch(pString);*/
        }
        public static bool isDouble(this string pString)
        {
            return double.TryParse(pString, out double d);

         /*   var regex = new Regex("^([+-]?(?=\\.\\d|\\d)(?:\\d+)?(?:\\.?\\d*))(?:[eE]([+-]?\\d+))?$", RegexOptions.IgnoreCase);
            return regex.IsMatch(pString);*/
        }
        public static bool isNumeric(this string pString)
        {
            return pString.StartsWith("-") ? pString.Substring(1).All(char.IsNumber) : pString.All(char.IsNumber);
        }

        public static bool isAlphaNumeric(this string pString)
        {
            return pString.All(char.IsLetterOrDigit);
        }

        public static bool isAlpha(this string pString)
        {
            return pString.All(char.IsLetter);
        }

        public static bool matchYes(this string pBase)
        {
            return pBase != null && match(pBase.ToLower(), "on", "1", "y", "yes", "true", "t");
        }

        public static bool matchNo(this string pBase)
        {
            return pBase != null && match(pBase.ToLower(), "off", "0", "n", "no", "false", "f");
        }

        public static bool match(this string pBase, params string[] pArguments)
        {
            if (pBase == null)
                return false;

            for (var i = 0; i < pArguments.Length; i++)
                if (pArguments[i] != null && (pArguments[i]).ToString().Trim().ToLower() == pBase.Trim().ToLower())
                    return true;


            return false;
        }

        public static string ToString(this double[] pValue, int pDecimalPlaces = 2)
        {
            return "[" + string.Join(", ", pValue.Select(x => x.R(pDecimalPlaces))) + "]";
        }

        public static double? Round(this double? pValue, int pDecimalPlaces = 2)
        {
            return pValue.HasValue ? Math.Round(pValue.Value, pDecimalPlaces) : (double?)null;
        }

        public static string R(this long? pValue, int pDecimalPlaces = 2)
        {
            return (pValue.HasValue) ? R(pValue.Value) : "EMPTY";
        }
        public static string R(this int pValue)
        {
            return R((long)pValue);
        }

        public static string R(this long pValue)
        {
            return pValue.ToString("#,###,###,###,##0.##", CultureInfo.InvariantCulture).Replace(",", " ");
        }

        public static string R(this DateTimeOffset? pValue, bool pHoursToo=false)
        {
            return (pValue.HasValue) ? R(pValue.Value, pHoursToo) : "EMPTY";
        }


        public static string R(this DateTimeOffset pValue, bool pHoursToo = true, bool pSecondsToo = false, bool pMilliseconds = false)
        {
            return pValue.ToString("dd.MM.yy") + (pHoursToo ? pValue.ToString(" HH:mm" + (pSecondsToo ? ":ss" : "")) : "") + (pMilliseconds ? " " + pValue.Millisecond.ToString() : "");
        }

        public static string R(this decimal? pValue, int pDecimalPlaces = 2)
        {
            return (pValue.HasValue) ? R(pValue.Value, pDecimalPlaces) : "EMPTY";
        }

        public static string R(this decimal pValue, int pDecimalPlaces = 2)
        {

            var result = Math.Round(pValue, pDecimalPlaces).ToString("#,###,###,###,##0.".PadLeft(pDecimalPlaces, '0') + "##########", CultureInfo.InvariantCulture).Replace(",", " ");

            return result;
        }

        public static string R(this double? pValue, int pDecimalPlaces = 2)
        {
            return (pValue.HasValue) ? R(pValue.Value) : "EMPTY";
        }

        public static string R(this double pValue, int pDecimalPlaces = 2, bool pShortBigNumbers = false)
        {
            if (pShortBigNumbers)
            {
                if (pValue > 1000000000d)
                    return Math.Round(pValue / 1000000000d) + "G";

                if (pValue > 1000000d)
                    return Math.Round(pValue / 1000000d) + "M";

                if (pValue > 10000d)
                    return Math.Round(pValue / 1000d) + "K";
            }



            var result = Round(pValue, pDecimalPlaces).Value.ToString("#,###,###,###,##0.############", CultureInfo.InvariantCulture).Replace(",", " ");

            return result;
        }

        public static DateTimeOffset DownAlign(DateTimeOffset pDateTime, double pInterval)
        {
            var index = (double)(Math.Floor(Utils.toUnix(pDateTime) / (double)pInterval)) * (double)pInterval;
            var start = Utils.fromUnix((long)index);

            return start;
        }


        public static byte[] compress(string str)
        {
            var bytes = Encoding.UTF8.GetBytes(str);

            using (var msi = new MemoryStream(bytes))
            using (var mso = new MemoryStream())
            {
                using (var gs = new GZipStream(mso, CompressionMode.Compress))
                {
                    msi.CopyTo(gs);
                    //CopyTo(msi, gs);
                }

                return mso.ToArray();
            }
        }

        public static string decompressString(byte[] bytes)
        {
            using (var msi = new MemoryStream(bytes))
            using (var mso = new MemoryStream())
            {
                using (var gs = new GZipStream(msi, CompressionMode.Decompress))
                {
                    gs.CopyTo(mso);
                    //CopyTo(gs, mso);
                }

                return Encoding.UTF8.GetString(mso.ToArray());
            }
        }



        public static byte[] readFile(string pFile, bool pDecompress = false)
        {
            var bytes = File.ReadAllBytes(pFile);
            if (bytes == null)
                return bytes;

            return pDecompress ? decompress(bytes) : bytes;
        }


        public static void writeFile(string pFile, string data, bool pCompress = false)
        {
            var directory = Path.GetDirectoryName(pFile);
            if (Directory.Exists(directory) == false)
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(pFile, data);
        }

        public static void writeFile(string pFile, byte[] data, bool pCompress = false)
        {
            var directory = Path.GetDirectoryName(pFile);
            if (Directory.Exists(directory) == false)
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(pFile, pCompress ? compress(data) : data);
        }

        public static byte[] compress(byte[] data)
        {
            using (MemoryStream outStream = new MemoryStream())
            {
                using (GZipStream gzipStream = new GZipStream(outStream, CompressionMode.Compress))
                using (MemoryStream srcStream = new MemoryStream(data))
                    srcStream.CopyTo(gzipStream);
                return outStream.ToArray();
            }
        }

        public static byte[] decompress(byte[] compressed)
        {
            using (MemoryStream inStream = new MemoryStream(compressed))
            using (GZipStream gzipStream = new GZipStream(inStream, CompressionMode.Decompress))
            using (MemoryStream outStream = new MemoryStream())
            {
                gzipStream.CopyTo(outStream);
                return outStream.ToArray();
            }
        }
        public static void CopyTo(Stream src, Stream dest)
        {
            byte[] bytes = new byte[4096];

            int cnt;

            while ((cnt = src.Read(bytes, 0, bytes.Length)) != 0)
            {
                dest.Write(bytes, 0, cnt);
            }
        }



        public static string Gunzip(byte[] bytes)
        {
            try
            {
                using (var msi = new MemoryStream(bytes))
                using (var mso = new MemoryStream())
                {
                    using (var gs = new GZipStream(msi, CompressionMode.Decompress))
                    {
                        //gs.CopyTo(mso);
                        CopyTo(gs, mso);
                    }

                    return Encoding.UTF8.GetString(mso.ToArray());
                }
            }
            catch (Exception e)
            {
                Log.error("GUNZIP", "Error decompressing (" + e.Message + ")");
            }

            return null;
        }

        public static byte[] Decompress(byte[] bytes)
        {
            using (var memoryStream = new MemoryStream(bytes))
            {

                using (var outputStream = new MemoryStream())
                {
                    using (var decompressStream = new GZipStream(memoryStream, CompressionMode.Decompress))
                    {
                        decompressStream.CopyTo(outputStream);
                    }
                    return outputStream.ToArray();
                }
            }
        }

        public static float[] MergeMetrics(float[] pTarget, float[] pOther)
        {
            for (var i = 0; i < Math.Min(pTarget.Length, pOther.Length); i++)
                if (pOther[i].isValid())
                    pTarget[i] = (pTarget[i].isValid() ? pTarget[i] : 0f) + pOther[i];

            return pTarget;
        }

        public static float[] MergeMetrics(float[] pTarget, Dictionary<int, float> pOther)
        {
            for (var i = 0; i < Math.Min(pTarget.Length, pOther.Keys.Max()); i++)
                pTarget[i] += pOther.ContainsKey(i) ? pOther[i] : 0f;

            return pTarget;
        }
        /*
        public static List<DataPoint> Ending(this List<DataPoint> data, int pPeriod, int pIndex=0) 
        {
            return data.GetRange(Math.Max(0, data.Count - pPeriod - 1 - pIndex), pPeriod);
        }
        */
        public static T[] SubArray<T>(this T[] data, int index, int length, T pDefault)
        {
            var len = Math.Min(Math.Abs(length), data.Length);
            T[] result = new T[len];

            if (length > 0)
                Array.Copy(data, index, result, 0, length);
            else
                for (var i = 0; i < len; i++)
                    result[len - i - 1] = index - i < 0 ? pDefault : data[index - i];

            return result;
        }


        public static double[] Sum(double[] pA, double[] pB)
        {

            for (var i = 0; i < Math.Min(pA.Length, pB.Length); i++)
                pA[i] += pB[i];


            return pA;
        }


        public static string Percent(this decimal pValue, int pPrecision = 2)
        {
            return Math.Round(pValue * 100m, pPrecision).ToString("######0.##") + "%";
        }

        public static string Percent(this decimal? pValue)
        {
            return pValue.HasValue ? Percent(pValue.Value) : "NULL";
        }



        public static string Percent(this double pValue, int pPrecision = 2)
        {
            return Math.Round(pValue * 100d, pPrecision).ToString("######0.##") + "%";
        }

        public static string Percent(this double? pValue)
        {
            return pValue.HasValue ? Percent(pValue.Value) : "NULL";
        }

        public static void Zero(this float[] pSet)
        {
            for (var i = 0; i < pSet.Length; i++)
                pSet[i] = 0;

        }

        public static void Zero(this List<float> pSet)
        {
            for (var i = 0; i < pSet.Count; i++)
                pSet[i] = 0;

        }

        public static void Zero(this List<double> pSet)
        {
            for (var i = 0; i < pSet.Count; i++)
                pSet[i] = 0;

        }
        public static void Zero(this double[] pSet, double pValue = 0)
        {
            for (var i = 0; i < pSet.Length; i++)
                pSet[i] = pValue;
        }

        public static long getMemoryUsedRaw()
        {
            return GC.GetTotalMemory(false);
        }

        public static double getMemoryUsed(bool pInGB = true)
        {


            return Math.Round(((double)GC.GetTotalMemory(false)) / (pInGB ? (1024d * 1024d * 1024d) : 1d), 2);
            /*
            Process proc = Process.GetCurrentProcess();

            if (proc!=null)
                return Math.Round(proc.PrivateMemorySize64 / (pInGB ? (1024d*1024d*1024d) : 1d), 2);

            return 0;*/
        }

        public static List<string> getPrivateMethods(Object pObject)
        {
            return pObject.GetType().GetMethods(BindingFlags.NonPublic | BindingFlags.Instance).Where(x => x.IsPublic == false).Select(x => x.Name).ToList();
        }
        public static T parseEnumAs<T>(string pPayload) where T : struct, Enum
        {
            try
            {
                return (T)Enum.Parse(typeof(T), pPayload, true);
            }
            catch (Exception e)
            {
                throw new Exception("Unknown enum (" + pPayload + ") for (" + typeof(T).Name + ")");
            }
        }
        public static string[] getFileConfiguration()
        {
            try
            {
                var cliArgsFile = File.Exists("cli.args") ? "cli.args" : Settings.LEGACY_CONFIG_FILE;
                if (!File.Exists(cliArgsFile))
                    return null;

                using var readingFile = new System.IO.StreamReader(cliArgsFile);
                var config = readingFile.ReadLine();

                if (string.IsNullOrWhiteSpace(config))
                    return null;

                var trimmed = config.Trim();
                // Skip INI/config files so they are not misparsed as CLI arguments
                if (!trimmed.StartsWith("-"))
                    return null;

                return trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            }
            catch (Exception)
            {

            }

            return null;
        }


        public static Type getTypeFor(string pClassName, string pNameSpace = null)
        {

            var candidates = new List<Type>();
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm.FullName.StartsWith("System."))
                    continue;

                foreach (var tps in asm.GetExportedTypes())
                    if (tps.Name == pClassName)
                        candidates.Add(tps);
            }

            if (candidates.Count() == 1)
                return candidates.First();

            var space = typeof(Cramos).Namespace + (pNameSpace != null ? "." + pNameSpace : "") + "." + pClassName;

            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm.FullName.StartsWith("System."))
                    continue;

                foreach (var tps in asm.GetExportedTypes())
                    if (tps.FullName == space)
                        return tps;
            }

            return null;
        }

        public static Type getTypeFor2(string pClassName, string pNameSpace = null)
        {
            try
            {
                var space = typeof(Cramos).Namespace + (pNameSpace != null ? "." + pNameSpace : "") + "." + pClassName;
                return Assembly.GetExecutingAssembly().GetType(space, true);
            }
            catch (Exception e)
            {
                var message = e.Message;
            }

            return null;
        }
        public static T getInstance<T>(string pClassName, string pNameSpace = null) where T : class
        {
            return (T)Activator.CreateInstance(getTypeFor(pClassName, pNameSpace));
        }

        public static bool classExists<T>(string pClassName, string pNameSpace = null) where T : class
        {
            try
            {
                var type = getTypeFor(pClassName, pNameSpace);
                return type != null && type.IsSubclassOf(typeof(T));
            }
            catch (Exception e)
            {
                var message = e.Message;
            }
            return false;
        }

        public static string Unpack(long value)
        {
            ulong a = (ulong)value; // make shift easy
            List<byte> bytes = new List<byte>(8);
            while (a != 0)
            {
                bytes.Add((byte)a);
                a >>= 8;
            }
            bytes.Reverse();
            var chunk = bytes.ToArray();
            return Convert.ToBase64String(chunk);

        }

        public static string onlyAlphaNumeric(this string s)
        {
            if (string.IsNullOrEmpty(s))
                return s;

            return Regex.Replace(s, "[^a-zA-Z0-9]", "");
        }
        public static long Pack(string pValue)
        {

            return (long)Standart.Hash.xxHash.xxHash64.ComputeHash(pValue, 0);
        }


        public static long Pack2(string pValue)
        {
            var payload = Regex.Replace(pValue, "[^a-zA-Z0-9]", String.Empty);
            payload = payload.Length % 2 == 1 ? payload += "0" : payload;
            payload = payload.Substring(0, Math.Min(payload.Length, 12));
            payload = payload.PadRight(12, '0');
            var chunk = Convert.FromBase64String(payload);
            ulong a = 0;
            for (int i = 0; i < Math.Min(chunk.Length, 8); i++)
            {
                a <<= 8;
                a |= chunk[i];
            }
            return (long)a;
        }

        public static ulong LongHash(string text)
        {
            return GetUInt64Hash(SHA1.Create(), text);
        }

        public static ulong GetUInt64Hash(HashAlgorithm hasher, string text)
        {
            using (hasher)
            {
                var bytes = hasher.ComputeHash(Encoding.Default.GetBytes(text));
                Array.Resize(ref bytes, bytes.Length + bytes.Length % 8); //make multiple of 8 if hash is not, for exampel SHA1 creates 20 bytes. 
                return Enumerable.Range(0, bytes.Length / 8) // create a counter for de number of 8 bytes in the bytearray
                    .Select(i => BitConverter.ToUInt64(bytes, i * 8)) // combine 8 bytes at a time into a integer
                    .Aggregate((x, y) => x ^ y); //xor the bytes together so you end up with a ulong (64-bit int)
            }
        }

        public static bool isSubClass<T>(string pClass) where T : class
        {
            var candidates = getClassesFor<T>().Select(x => x.Name);

            return candidates.Contains(pClass);
        }
        /*
        public static List<Type> getSubClasses<T>() where T : class
        {

            var workset = typeof(T).Assembly.GetTypes();

            var tmp = workset.Where(x => x.Name.StartsWith("TestMLModel"));

            return workset.Where(t => t.IsSubclassOf(typeof(T)) && t.IsAbstract==false).ToList();
        }
        */
        public static string print(this DateTimeOffset pDT, string pFormat = "dd/MM hh:mm")
        {
            return pDT.ToLocalTime().ToString(pFormat);
        }

        public static string print(this DateTimeOffset? pDT, string pFormat = "dd/MM hh:mm")
        {
            return pDT.HasValue ? pDT.Value.print(pFormat) : "<undefined>";
        }

        public static long getLongUniqueID(DateTimeOffset? pSeed = null)
        {
            return (long)((getGenericID(pSeed)) + new Random().Next(0, 9999));
        }

        private static long getGenericID(DateTimeOffset? pSeed = null)
        {
            return (pSeed ?? Cramos.RealNow()).ToUnixTimeMilliseconds() * 1000;
        }

        /*
         * 
        public static long getUpdateStartID()
        {
            return getGenericID();
        }
        */

        public static DateTimeOffset updateIdToDate(long pID)
        {
            //16343124108482
            return DateTimeOffset.FromUnixTimeMilliseconds((long)(pID / 10d));
        }

        public static List<List<T>> ChunkBy<T>(this List<T> source, int chunkSize)
        {
            return source
                .Select((x, i) => new { Index = i, Value = x })
                .GroupBy(x => x.Index / chunkSize)
                .Select(x => x.Select(v => v.Value).ToList())
                .ToList();
        }

        public static object GetDefault(Type type)
        {
            // If no Type was supplied, if the Type was a reference type, or if the Type was a System.Void, return null
            if (type == null || !type.IsValueType || type == typeof(void))
                return null;

            // If the supplied Type has generic parameters, its default value cannot be determined
            if (type.ContainsGenericParameters)
                throw new ArgumentException(
                    "{" + MethodInfo.GetCurrentMethod() + "} Error:\n\nThe supplied value type <" + type +
                    "> contains generic parameters, so the default value cannot be retrieved");

            // If the Type is a primitive type, or if it is another publicly-visible value type (i.e. struct), return a 
            //  default instance of the value type
            if (type.IsPrimitive || !type.IsNotPublic)
            {
                try
                {
                    return Activator.CreateInstance(type);
                }
                catch (Exception e)
                {
                    throw new ArgumentException(
                        "{" + MethodInfo.GetCurrentMethod() + "} Error:\n\nThe Activator.CreateInstance method could not " +
                        "create a default instance of the supplied value type <" + type +
                        "> (Inner Exception message: \"" + e.Message + "\")", e);
                }
            }

            // Fail with exception
            throw new ArgumentException("{" + MethodInfo.GetCurrentMethod() + "} Error:\n\nThe supplied value type <" + type +
                "> is not a publicly-visible type, so the default value cannot be retrieved");
        }
        /*
        public static void CopyProperties(this object source, object destination, bool pCopyNullsToo = false, bool pOnlyModified = true)
        {
            // If any this null throw an exception
            if (source == null || destination == null)
                throw new Exception("Source or/and Destination Objects are null");
            // Getting the Types of the objects
            Type typeDest = destination.GetType();
            Type typeSrc = source.GetType();

            // Collect all the valid properties to map

            var results = from srcProp in typeSrc.GetProperties()
                          let targetProperty = typeDest.GetProperty(srcProp.Name)
                          where srcProp.CanRead
                          && targetProperty != null
                          && (targetProperty.GetSetMethod(true) != null && !targetProperty.GetSetMethod(true).IsPrivate)
                          && (targetProperty.GetSetMethod().Attributes & MethodAttributes.Static) == 0
                          && targetProperty.PropertyType.IsAssignableFrom(srcProp.PropertyType)
                          select new { sourceProperty = srcProp, targetProperty = targetProperty };

            foreach (var props in results)
            {
                if (props.targetProperty.PropertyType.IsSubclassOf(typeof(Context)))
                {
                    props.targetProperty.SetValue(destination, (props.sourceProperty.GetValue(source, null) as Context).cloneAndMerge());
                }
                else
                {
                    if ((pCopyNullsToo || props.sourceProperty.GetValue(source, null) != null) && (pOnlyModified == false || ((source is Context) && (source as Context)._isModified(props.sourceProperty.Name))))
                        props.targetProperty.SetValue(destination, props.sourceProperty.GetValue(source, null), null);
                }
            }
        }*/

     
        public static long getIndex(DateTimeOffset pTS, int pRes)
        {
            return getIndex((long)pTS.ToUnixTimeSeconds(), pRes);
        }

        public static long getIndexByNanos(long pTS, int pRes)
        {
            return getIndex((long) (pTS/ 1000_000_000), pRes);
        }

   
        public static long getIndex(long pUnix, int pRes)
        {
            return (long)Math.Floor((double)pUnix / (double)pRes) * (long)pRes;
        }

        public static List<string> classToTable<C>(bool pFlatten = true) where C : class
        {
            var result = new List<string>();

            var properties = pFlatten ? typeof(C).GetProperties() : typeof(C).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            foreach (PropertyInfo property in properties)
            {
                string type = null;


                //    var underlying = (property.PropertyType.UnderlyingSystemType);

                var nullable = Nullable.GetUnderlyingType(property.PropertyType) != null;

                var baseType = nullable ? Nullable.GetUnderlyingType(property.PropertyType) : property.PropertyType;

                switch (Type.GetTypeCode(baseType))
                {
                    case TypeCode.String:
                        type = "varchar(128)";
                        break;

                    case TypeCode.SByte:
                    case TypeCode.UInt16:
                    case TypeCode.UInt32:
                    case TypeCode.UInt64:
                    case TypeCode.Int16:
                    case TypeCode.Int32:
                    case TypeCode.Int64:
                        type = "bigint default 0";
                        break;


                    case TypeCode.Decimal:
                        type = "numeric default 0";
                        break;

                    case TypeCode.Double:
                    case TypeCode.Single:
                        type = "double precision default 0";
                        break;

                }

                if (type == null && (baseType).Equals(typeof(DateTimeOffset)))
                {
                    type = "timestamp with time zone";
                }

                if (type != null)
                    result.Add(property.Name + " " + type + (nullable ? "" : " not null "));
            }


            return result;
        }

        public static string print(this string pD, int pPadding = 20)
        {
            return pD.PadRight(pPadding);
        }
        public static string print(this Decimal pD, int pPadding = 20)
        {
            return pD.ToString("# ### ### ##0.####").PadRight(pPadding);
        }

        public static string print(this double pD, int pPadding = 20)
        {
            return pD.ToString("# ### ### ##0.####").PadRight(pPadding);
        }

        public static long toUnix(DateTimeOffset pTS)
        {
            return (long)pTS.ToUnixTimeSeconds(); // (pTS - new DateTime(1970, 1, 1, 0, 0, 0, 0)).TotalSeconds;
        }


        public static DateTimeOffset? roundToMinute(DateTimeOffset? d)
        {
            return d.HasValue ? roundToMinute(d.Value) : null;
        }

        public static DateTimeOffset roundToMinute(DateTimeOffset d)
        {
            return new DateTimeOffset(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0, new TimeSpan());
        }
        public static string RemoveSpecialCharacters(this string str)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in str)
            {
                if ((c == '*') || (c == ',') || (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '.' || c == '_' || c == '-' || c == '*' || c == '%')
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }


        public static DateTimeOffset roundToDay(DateTimeOffset d)
        {
            return new DateTimeOffset(d.Year, d.Month, d.Day, 0, 0, 0, new TimeSpan());
        }

        public static DateTimeOffset? roundToDay(DateTimeOffset? d)
        {
            return d.HasValue == false ? d : roundToDay(d.Value);
        }
        public static DateTimeOffset? roundToHour(DateTimeOffset? d)
        {
            return d.HasValue ? new DateTimeOffset(d.Value.Year, d.Value.Month, d.Value.Day, d.Value.Hour, 0, 0, new TimeSpan()) : (DateTimeOffset?)null;
        }
        public static DateTimeOffset roundToHour(DateTimeOffset d)
        {
            return new DateTimeOffset(d.Year, d.Month, d.Day, d.Hour, 0, 0, new TimeSpan());
        }

        public static DateTimeOffset fromUnix(long pUnixTS)
        {
            return DateTimeOffset.FromUnixTimeSeconds(pUnixTS); // new DateTime(1970, 1, 1, 0, 0, 0, 0).AddSeconds(pUnixTS);
        }



        /*
        public static void setStaticValue(Type pType, string pName,  string pValue, BindingFlags pQualifier)
        {
            var field = pType.GetField(pName, pQualifier);

            // Normally the first argument to "SetValue" is the instance
            // of the type but since we are mutating a static field we pass "null"
            field.SetValue(pType, pValue);

        }


        public static void setValue(Type pType, string pName, string pValue, BindingFlags pQualifier)
        {
            foreach (var item in pType.GetRuntimeFields())
                if (item.Name == pName)
                {
                    item.SetValue(null, pValue);
                }
            

            // Normally the first argument to "SetValue" is the instance
            // of the type but since we are mutating a static field we pass "null"
            //field.SetValue(pType, pValue);

        }*/
        public static string dateToPrettyAge(DateTimeOffset? pDatetime, bool pAllowSeconds = true, bool pRoundHighNumbers = true)
        {
            return TimeSpanToStringValue(DateTimeOffset.Now - pDatetime.Value, pAllowSeconds, pRoundHighNumbers);
        }

        public static string dateToPrettyAgeUnit(DateTimeOffset? pDatetime, bool pAbreviate = true, bool pAllowSeconds = true)
        {
            return TimeSpanToStringUnit(DateTimeOffset.Now - pDatetime.Value, pAbreviate, pAllowSeconds);
        }

        public static string SecondsToStringValue(long pSpan, bool pAllowSeconds = true, bool pRoundHighNumbers = true)
        {
            return TimeSpanToStringValue(new TimeSpan(0, 0, (int)pSpan), pAllowSeconds, pRoundHighNumbers);
        }

        public static string TimeSpanToLiteral(TimeSpan? pSpan, bool pAllowSeconds = true, bool pRoundHighNumbers = true)
        {

            return TimeSpanToStringValue(pSpan, pAllowSeconds, pRoundHighNumbers) + TimeSpanToStringUnit(pSpan, true, pAllowSeconds);
        }

        public static string TimeToPretty(TimeSpan? pSpan, bool pAllowSeconds = true, bool pRoundHighNumbers = true)
        {

            if (pSpan.HasValue == false)
            {
                return null;
            }

            if (pAllowSeconds && pSpan.Value.TotalSeconds < 60)
            {
                return string.Format("{0:0}s", pSpan.Value.TotalSeconds);
            }

            if (pSpan.Value.TotalMinutes < 60)
            {
                return string.Format("{0:0}m {1:0}s", Math.Max(Math.Floor(pSpan.Value.TotalMinutes), 1), pSpan.Value.TotalSeconds % 60);
            }

            if (pSpan.Value.TotalHours < 24)
            {
                return string.Format("{0:0.#}h", pRoundHighNumbers && pSpan.Value.TotalHours > 2 ? Math.Round(pSpan.Value.TotalHours) : pSpan.Value.TotalHours);
            }

            return string.Format("{0:0.#}d", pSpan.Value.TotalDays);
        }


        public static string TimeSpanToStringValue(TimeSpan? pSpan, bool pAllowSeconds = true, bool pRoundHighNumbers = true)
        {

            if (pSpan.HasValue == false)
            {
                return null;
            }

            if (pAllowSeconds && pSpan.Value.TotalSeconds < 60)
            {
                return string.Format("{0:0}", pSpan.Value.TotalSeconds);
            }

            if (pSpan.Value.TotalMinutes < 60)
            {
                return string.Format("{0:0} {1:0}", Math.Max(Math.Floor(pSpan.Value.TotalMinutes), 1), pSpan.Value.TotalSeconds % 60);
            }

            if (pSpan.Value.TotalHours < 24)
            {
                return string.Format("{0:0.#}", pRoundHighNumbers && pSpan.Value.TotalHours > 2 ? Math.Round(pSpan.Value.TotalHours) : pSpan.Value.TotalHours);
            }

            return string.Format("{0:0.#}", pSpan.Value.TotalDays);
        }


        public static string SecondsToStringUnit(long pSpan, bool pAbreviate = true, bool pAllowSeconds = true)
        {
            return TimeSpanToStringUnit(new TimeSpan(0, 0, (int)pSpan), pAbreviate, pAllowSeconds);
        }

        public static string TimeSpanToStringUnit(TimeSpan? pSpan, bool pAbreviate = true, bool pAllowSeconds = true)
        {
            if (pSpan.HasValue == false)
            {
                return null;
            }

            if (pAllowSeconds && Math.Abs(pSpan.Value.TotalSeconds) < 60)
            {
                return pAbreviate ? "s" : "seconds";
            }

            if (Math.Abs(pSpan.Value.TotalMinutes) < 60)
            {
                return pAbreviate ? "m" : "minutes";
            }

            if (Math.Abs(pSpan.Value.TotalHours) < 24)
            {
                return pAbreviate ? "h" : "hours";
            }

            return pAbreviate ? "d" : "days";
        }
    }
}
