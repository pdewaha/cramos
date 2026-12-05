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
    public class DBStageLabels : DBStaging
    {

        protected Label[] dataset;
        protected int index;

        public DBStageLabels(DB pDB) : base(pDB)
        {
            index = 0;
        }

        public bool execute(Label[] pLabels)
        {
            this.dataset = pLabels;

            var columns = new Dictionary<string, string>(){
                { "runid", "bigint" },
                { "tag", "TimestampTz"},
                { "direction","integer"},
                { "gain", "double precision"},
                { "potential", "double precision"},
                { "drawdown",  "double precision"},
                { "duration", "double precision"},
                { "risk", "double precision"},
            };
           

            if (this.prepare("label", false, true, columns, null) == false)
            {
                Log.error("DB", "Couldn't prepare staging for ("+this.GetType().Name+")");
                return false;
            }

            return true;
        }

        protected override string transfer()
        {
            return null;
        }

        protected override bool writer(NpgsqlBinaryImporter pWriter)
        {
            if (this.index >= this.dataset.Count())
                return false;            

            var row = this.dataset[this.index];

            pWriter.StartRow();
            pWriter.Write((long)row.runid, NpgsqlDbType.Bigint);
            pWriter.Write(row.tag, NpgsqlDbType.TimestampTz);
            pWriter.Write((int)row.direction, NpgsqlDbType.Integer);
            pWriter.Write(row.gain, NpgsqlDbType.Double);
            pWriter.Write(row.potential, NpgsqlDbType.Double);
            pWriter.Write(row.drawdown, NpgsqlDbType.Double);
            pWriter.Write(row.duration, NpgsqlDbType.Double);
            pWriter.Write(row.risk, NpgsqlDbType.Double);

            this.index++;

            return true;
        }
    }
}

