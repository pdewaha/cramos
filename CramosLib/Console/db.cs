using Dapper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class db : Command
    {
        public override void help()
        {
            Log.console("db size");
            Log.console("db logged/unlogged");
            Log.console("db connections");
            Log.console("db create");
            Log.console("db reset");
            Log.console("db truncate");
            Log.console("db wipe");
            Log.console("db synchronize");

        }

        async public Task<bool> size()
        {

            var tables = new string[] { "position", "run", "plan", "candle", "trade", "label" };

            foreach (var item in tables)
            {
                var co = this.db.Scalar<int?>(string.Format("SELECT count(*) FROM {0}", item));
                Log.console("Table count "+item + "\t" + (co ?? 0d).R().PadLeft(10));
            }

            var result = this.db.Scalar<string>("SELECT pg_size_pretty(pg_database_size('" + this.cramos.mod<DBMS>().getDatabase() + "'))");
            Log.console("Total db size (" + result + ")");

            return true;
        }

        async public Task<bool> connections()
        {
            var connections = this.mod<DBMS>().getConnections();

            Log.info("DB", "Local connections perspective ("+connections.Count()+") with (" +  string.Join(", ", connections) + ")");

            var sql = @" 
                        select * from
                            (select count(*) used from pg_stat_activity) q1,
                            (select setting::int res_for_super from pg_settings where name =$$superuser_reserved_connections$$) q2,
                            (select setting::int max_conn from pg_settings where name =$$max_connections$$) q3";

            var result = this.db.Query(sql);
            if (result.Count() > 0)
            {
                var numbers = result.First();
                Log.info("DB", "Remove perspective connections used: (" + numbers.used + ")\t Connections reserved for superuser: (" + numbers.res_for_super + ")\tMaximum available: (" + numbers.max_conn + ")");
            }

            return true;
        }

        async public Task<bool> logged()
        {
            Log.console("Working...");
            this.db.setLogged(true);
            Log.console("Done, databases are now safe");

            return true;
        }

        async public Task<bool> unlogged()
        {
            Log.console("Working...");
            this.db.setLogged(false);
            Log.console("Done, databases are now vulnerable");

            return true;
        }

        async public Task<bool> create()
        {
            if (this.requestConfirm("ATTENTION, you are deleting the DB and recreating it") == false)
                return true;

            if (new DBCreator().create(this.cramos))
                Log.console("DB creation successful");

            return true;
        }

        async public Task<bool> reset()
        {
            var tables = new string[] { "pnl", "performancereport", "orderupdate", "node", "label", "exchangeorder", "run", "plan"}; // run,  "plan",

            if (this.requestConfirm("ATTENTION, you emptying following tables ["+String.Join(",", tables)+"]") == false)
                return true;

            foreach (var item in tables)
                this.db.execute(string.Format("TRUNCATE {0}", item));


            this.db.execute("SELECT setval('cramosid', 1000, false)");

            Log.console("Done wiping...");

            return true;
        }/*
        async public Task<bool> truncate(string pDistance)
        {

            var distance = double.Parse(pDistance);
            if (distance > -Settings.MIN_HISTORY_DAY_DEPTH)
            {
                Log.console("Need at least "+Settings.MIN_HISTORY_DAY_DEPTH+" days in the past to truncate, e.g. db truncate -99");
                return false;
            }

            if (this.db.truncate(Utils.roundToDay(Cramos.RealNow().AddDays(-Math.Abs(distance)))) == false)
                Log.console("Failed..");
            else
                Log.console("Done..");

            return true;
        }
        /*
        async public Task<bool> sync()
        {
            return await synchronize();
        }


        async public Task<bool> synch()
        {
            return await synchronize();
        }
        */
      


        async public Task<bool> wipe(string pMode=null)
        {
            if (this.requestConfirm("ATTENTION, you are deleting the DB")==false)
                return true;


            if (pMode != null)
            {
                Log.console("Wiping parts of DB");

                string sql = null;

                if (pMode.match("positions"))
                    sql = @"DELETE FROM position";

                if (pMode.match("reports"))
                    sql = @"DELETE FROM performancereport";

                if (sql != null)
                {
                    var affected = this.db.execute(sql);

                    Log.info("CONSOLE", "(" + affected + ") affected");
                }
            }
            else
            {

                Log.console("Wiping while DB");

                foreach (var item in new string[] { /*"candle", "trade", */"logentry", "asset", "position", "performancereport"})
                    this.db.execute("TRUNCATE " + item, new { });

                Log.console("Wiping done");
            }

            return true;
        }
    }
}