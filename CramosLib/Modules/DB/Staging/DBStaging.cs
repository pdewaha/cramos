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
    abstract public class DBStaging : co
    {

        private DB db;
        protected NpgsqlConnection connection => db.connection;

        private Dictionary<string, string> columns;
        private string baseTable;
        private string targetTable;



        public DBStaging(DB pDB)
        {
            this.db = pDB;
        }

        public void close()
        {
            db.close();
        }

        abstract protected bool writer(NpgsqlBinaryImporter pWriter);
        abstract protected string transfer();



        protected bool prepare(string pBaseTable, bool pDisableTriggers, bool pDirectImport, Dictionary<string, string> pTemporaryColumns, string[] pIndexes = null)
        {
            try
            {
                string sql =null;

                if (pBaseTable == null || pTemporaryColumns == null || pTemporaryColumns.Count() == 0)
                    return false;

                if (pDisableTriggers)
                {
                    this.db.setTriggers(false);
                    // this.db.connection.Execute(String.Format("ALTER TABLE {0} DISABLE TRIGGER ALL", this.targetTable));
                }

                this.baseTable = pBaseTable;
                this.targetTable = pBaseTable;
                this.columns = pTemporaryColumns;

                /*
                if (this.db.connection.Execute("TRUNCATE " + this.baseTable, new { }) == 0)
                    return false;
                */

                if (pDirectImport==false)
                {                    
                    this.targetTable = pBaseTable + Math.Abs((new Random()).Next());                    

                    sql = @" CREATE TEMP TABLE {0} (" + String.Join(",", this.columns.Select(x => x.Key + " " + x.Value)) + ");";

                    if (pIndexes != null)
                        sql += "CREATE INDEX {0}_idx ON {0} (" + String.Join(",", pIndexes) + ");";

                    sql = string.Format(sql, this.targetTable);

                    if (this.db.connection.Execute(sql, new { }) == 0)
                        return false;
                }

                sql = "COPY " + this.targetTable + " (" + String.Join(",", this.columns.Keys) + ") FROM STDIN (FORMAT BINARY)";


                var items = 0;

                using (var writer = this.connection.BeginBinaryImport(sql))
                {

                    while (this.writer(writer))
                    {
                        items++;
                    }

                    var count = writer.Complete();

                    Log.info("STORE", "Bulk copied/imported  (" + count + ") into ("+this.targetTable+") for (" + this.baseTable + ")");
                }

                if (items == 0 || pDirectImport)
                    return true;

                sql = this.transfer();

                if (sql == null && sql.Length == 0)
                    return true;

                sql = String.Format(sql, this.baseTable, this.targetTable);

                return this.db.connection.Execute(sql, new { }) > 0;
            }
            catch (Exception e)
            {
                Log.error("DB", "Couldn't stage for (" + this.baseTable + ") (" + e.Message + ")", e);
                return false;

            }
            finally
            {
                if (pDisableTriggers)
                {
                    this.db.setTriggers(true);
                    //this.db.connection.Execute(String.Format("ALTER TABLE {0} ENABLE TRIGGER ALL", this.targetTable));
                }
            }

            return true;
        }
    }
}

