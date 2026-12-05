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
{/*
    public class DBStageComputedCandles : DBStaging
    {
        protected Candle[] dataset;
        protected int index;

        public DBStageComputedCandles(DB pDB) : base(pDB)
        {
            index = 0;
        }     

        public bool execute(DateTimeOffset pMonth, Candle[] pUpdates)
        {
            this.dataset = pUpdates;

            var columns = new Dictionary<string, string>(){
                { "asset",       "bigint" },
                { "resolution",  "integer" },
                { "timeindex",   "bigint" },
                { "computed",   "double precision[]" }
            };

            var directImport = false;

            var table = "candle_" + pMonth.ToString("yyyy_MM_dd");

            if (this.prepare(table, false, directImport, columns, new string[] { "asset", "resolution", "timeindex" }) == false)
            {
                Log.error("DB", "Couldn't prepare staging");
                return false;
            }


            if (pUpdates.Count() > 0)
                Counters.get().TreatedCandles += pUpdates.Count();

            return true;
        }

        protected override string transfer()
        {
            var sql = @" 
                        UPDATE {0} as t
                            SET computed = s.computed                        
                            FROM {1} as s
                            WHERE s.asset = t.asset AND s.resolution=t.resolution AND s.timeindex=t.timeindex";

            return sql;
        }

        protected override bool writer(NpgsqlBinaryImporter pWriter)
        {
            if (this.index >= this.dataset.Count())
                return false;

            pWriter.StartRow();
            pWriter.Write((long)this.dataset[index].asset, NpgsqlDbType.Bigint);
            pWriter.Write((long)this.dataset[index].resolution, NpgsqlDbType.Integer);
            pWriter.Write((long)this.dataset[index].timeindex, NpgsqlDbType.Bigint);
            pWriter.Write(this.dataset[index].computed, NpgsqlDbType.Double | NpgsqlDbType.Array);

            this.index++;

            return true;
        }
    }*/
}

