using ICSharpCode.SharpZipLib.GZip;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Cramos
{
    public static class StoreLegacy
    {
        /*
        public static List<TradeUpdate> getLegacyForm(string pFolder, string pFile, DateTimeOffset pDate)
        {
            var filename = pFolder + pFile;

            if (Directory.Exists(pFolder) == false || File.Exists(filename) == false)
                return null;

            var result = new List<TradeUpdate>();

            using (FileStream fileStram = new FileStream(filename, FileMode.Open, FileAccess.Read))
            using (GZipInputStream zipStream = new GZipInputStream(fileStram))
            using (StreamReader sr = new StreamReader(zipStream))
            {
                string payload = null;
                while ((payload = sr.ReadLine()) != null)
                {

                    var trade = JsonConvert.DeserializeObject<TradeUpdate>(payload);
                    if (trade == null)
                        return null;
           
                    if (Utils.roundToDay(trade.datetime) == Utils.roundToDay(pDate))
                        result.Add(trade);
                }
            }

            return result.OrderBy(x => x.id).ToList();
        }
        */
    }
}
