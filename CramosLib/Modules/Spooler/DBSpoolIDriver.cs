using Dapper;
using Newtonsoft.Json;
using Npgsql;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{    /*
    public class DBSpoolDriver : SpoolDriver
    {

        public DBSpoolDriver(Spooler pSpooler) : base(pSpooler)
        {

        }

        public override bool execute(Assets pAsset, DateTimeOffset pStart, DateTimeOffset pStop, long pMinID, bool pEnabledOnly)
        {
            using (crono.start("DBSpoolDriver"))
            {
                try
                {
                    this.result.Clear();

                    var inStatement = pAsset.generateWhitelist(pEnabledOnly) == null ? "" : "AND asset in (" + String.Join(",", pAsset.generateWhitelist(pEnabledOnly)) + ")";

                    var result = new List<TradeUpdate>();

                    var sql = @"
                                SELECT * 
                                    FROM trade
                                    WHERE datetime >= @minTS and id > @minID And datetime < @minTS + interval '3 months' AND datetime < @stop
                                    %%INSTATEMENT%%
                                    ORDER BY id 
                                    LIMIT @depth;";

                    sql = sql.Replace("%%INSTATEMENT%%", inStatement);

                    var set = db.Query(sql, new
                    {
                        minTS = pStart,
                        stop = pStop,
                        minID = pMinID,
                        depth = Settings.SPOOL_SIZE_DEPTH
                    });

                    if (set == null)
                    {
                        Log.warning("SPOOLER", "Couldn't spool updates from DB");
                        return false;
                    }

                    foreach (var item in set)
                        this.addResult(new Trade() { asset = item.asset, id = item.id, datetime = item.datetime, size = item.size, price = item.price, metrics = item.metrics, computed = item.computed});

                    return set.Count() > 0;
                }
                catch (Exception e)
                {
                    Log.error("SPOOLER", "Error during fetch of materialized db datapoints (" + e.Message + ")", e);
                }                               
            }

            return false;
        }
}*/
}
