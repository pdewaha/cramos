using Dapper;
using Dapper.Contrib.Extensions;
using Newtonsoft.Json;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class DBStageComputedTrades : DBStaging
    {
        protected Trade[] dataset;
        protected int index;

        public DBStageComputedTrades(DB pDB) : base(pDB)
        {
            index = 0;
        }

        public bool execute(DateTimeOffset pMonth, Trade[] pUpdates)
        {
            this.dataset = pUpdates;

            var columns = new Dictionary<string, string>(){
                { "id",         "bigint" },
                { "datetime",         "timestamptz" },
                { "computed",   "double precision[]" }
            };

            var directImport = false;

            var table = "trade_" + pMonth.ToString("yyyy_MM_dd");

            Counters.get().ComputedTradesInvokes++;

            if (this.prepare(table, false, directImport, columns, new string[] {"id", "datetime"}) == false)
            {
                Log.error("DB", "Couldn't prepare staging");
                return false;
            }

            return true;
        }

        protected override string transfer()
        {

            var sql = @" 
                        UPDATE {0} as t
                            SET computed = s.computed                        
                            FROM {1} as s
                            WHERE s.id = t.id";

            return sql;
        }

        protected override bool writer(NpgsqlBinaryImporter pWriter)
        {/*
            if (this.index >= this.dataset.Count())
                return false;

            pWriter.StartRow();
            pWriter.Write((long)this.dataset[index].id, NpgsqlDbType.Bigint);
            pWriter.Write(this.dataset[index].datetime, NpgsqlDbType.TimestampTz);
            pWriter.Write(this.dataset[index].computed, NpgsqlDbType.Double | NpgsqlDbType.Array);

            this.index++;*/

            return true;
        }
    }
}

