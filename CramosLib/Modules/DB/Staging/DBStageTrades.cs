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
    public class DBStageTrades : DBStaging
    {

        protected Trade[] dataset;
        protected int index;
        protected long? id;

        public DBStageTrades(DB pDB) : base(pDB)
        {
            index = 0;
        }

        public bool execute(DateTimeOffset pMonth, Trade[] pUpdates, bool pDisableTriggers)
        {
            this.dataset = pUpdates;

            if (pUpdates.Length < 100) {

                try
                {
                    
                    if (pDisableTriggers)
                        this.db.setTriggers(false);

        //            Log.info("STAGING", "Decided for classical insert due to low volume (" + pUpdates.Length + ") on trades");

                    return this.importTrades(pUpdates);
                }
                finally
                {
                    if (pDisableTriggers)
                        this.db.setTriggers(true);
                }
            }

            var columns = new Dictionary<string, string>(){
                { "id", "bigint" },
                { "asset", "bigint"},
                { "datetime", "TimestampTz"},
                { "side","integer"},
                { "price", "double precision"},
                { "size", "double precision"},
                { "metrics", "double precision[]"},
                { "computed", "double precision[]"}
            };

            var directImport = false;

            var table = "trade_" + pMonth.ToString("yyyy_MM_dd");


            if (this.prepare(table, pDisableTriggers, directImport, columns, new string[] { "id", "datetime" }) == false)
            {
                Log.error("DB", "Couldn't prepare staging for ("+this.GetType().Name+")");
                return false;
            }

            return true;
        }

        protected override string transfer()
        {

            var sql = @" 
                        INSERT INTO {0} AS trade
                            SELECT * FROM {1}
                            ON CONFLICT (id,datetime) 
                            DO UPDATE SET
                            asset=EXCLUDED.asset, 
                            datetime=EXCLUDED.datetime, 
                            side=EXCLUDED.side, 
                            price=EXCLUDED.price, 
                            size=EXCLUDED.size, 
                            metrics=EXCLUDED.metrics,   
                            computed=EXCLUDED.computed";

            return sql;
        }

        protected override bool writer(NpgsqlBinaryImporter pWriter)
        {/*
            do
            {
                if (this.index >= this.dataset.Count())
                    return false;

                var row = this.dataset[this.index];

                if (id.HasValue == false || id.Value != row.id)
                {
                    id = row.id;

                    var metricsLen = Features.getIndicatorSize<Features.Metric>();
                    var metrics = row.metrics.Length > metricsLen ? row.metrics.SubArray(0, metricsLen, float.NaN) : row.metrics;

                    pWriter.StartRow();
                    pWriter.Write((long)row.id, NpgsqlDbType.Bigint);
                    pWriter.Write((long)row.asset, NpgsqlDbType.Bigint);
                    pWriter.Write(row.datetime, NpgsqlDbType.TimestampTz);
                //    pWriter.Write(row.side, NpgsqlDbType.Integer);
                    pWriter.Write(row.price, NpgsqlDbType.Double);
                    pWriter.Write(row.size, NpgsqlDbType.Double);
                    pWriter.Write(metrics, NpgsqlDbType.Double | NpgsqlDbType.Array);
                    pWriter.Write(row.computed ?? new float[] { }, NpgsqlDbType.Real | NpgsqlDbType.Array);

                    return true;
                }

                this.index++;

            } while(true);
            */
            return false;
        }

        public bool importTrades(Trade[] pUpdates)
        {
            /*
            try
            {

                var sql = @"
                        INSERT 
                        INTO trade (id, asset, datetime, side, price, size, metrics, computed) 
                        VALUES  (@id, @asset, @datetime, @side, @price, @size, @metrics, @computed)
                        ON CONFLICT DO NOTHING";

                var cmd = this.connection.CreateCommand();

                cmd.CommandText = string.Format(sql);

                var _id = cmd.Parameters.Add("id", NpgsqlDbType.Bigint);
                var _asset = cmd.Parameters.Add("asset", NpgsqlDbType.Bigint);
                var _datetime = cmd.Parameters.Add("datetime", NpgsqlDbType.TimestampTz);
                var _side = cmd.Parameters.Add("side", NpgsqlDbType.Integer);
                var _price = cmd.Parameters.Add("price", NpgsqlDbType.Double);
                var _size = cmd.Parameters.Add("size", NpgsqlDbType.Double);
                var _metrics = cmd.Parameters.Add("metrics", NpgsqlDbType.Array | NpgsqlDbType.Double);
                var _computed = cmd.Parameters.Add("computed", NpgsqlDbType.Array | NpgsqlDbType.Double);

                cmd.Prepare();

                foreach (var item in pUpdates)
                {
                    try
                    {
                        _id.Value = item.ID;
                        _asset.Value = item.asset;
                        _datetime.Value = item.datetime;
                        //_side.Value = item.side;
                        _price.Value = item.price;
                        _size.Value = item.size;
                        //_metrics.Value = item.metrics;
                        _computed.Value = item.computed;
                        cmd.ExecuteNonQuery();
                    }
                    catch (Exception e)
                    {
                        Log.error("HISTORIZER", "Couldn't insert trade (" + item.ID + ") for asset (" + Utils.Unpack(item.asset) + ")", e);
                        return false;
                    }
                }
            }
            catch (Exception e)
            {
                Log.error("DB", "Couldn't import trades (" + e.Message + ")", e);
                return false;
            }
            */
            return true;
        }
    }
}

