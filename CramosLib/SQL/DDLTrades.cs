using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Cramos
{

    class DDLTrades : DDL
    {

        public DDLTrades() 
        {

        }


        public override string getCreation()
        {
            /*
            //--   side int not null,
            var result = @"
                             DROP TABLE IF EXISTS trades.trade CASCADE;
                             CREATE UNLOGGED TABLE IF NOT EXISTS trades.trade (
                                id bigint not null, 
                                asset bigint not null,
                                datetime timestamp with time zone not null,          
                             
                                price double precision not null,
                                size double precision not null,
                                metrics double precision[] not null default '{}'::double precision[],
                                computed double precision[] not null default '{}'::double precision[],
                                primary key (id, datetime)
                             ) PARTITION BY RANGE (datetime);
                        ";


            //CREATE % UNLOGGED % TABLE IF NOT EXISTS trade_{ 0} (LIKE trade INCLUDING ALL, CHECK(datetime >= DATE '{1}' AND datetime < DATE '{2}')) inherits(trade);


            result += @"CREATE INDEX trade_idx ON trade (asset, datetime);";


            var pointer = Settings.DB_START_TIME;

            for (var i = 0; i < Settings.DDL_TIMEFRAME*31; i++)
            {
                var subTables = @"
                                    DROP TABLE IF EXISTS trades.trade_{0};
                                    CREATE UNLOGGED TABLE trades.trade_{0} PARTITION OF trades.trade FOR VALUES FROM('{1}') TO ('{2}');";
                
                //var subTables = "CREATE UNLOGGED  TABLE IF NOT EXISTS trade_{0} (LIKE trade INCLUDING ALL, CHECK (datetime >= DATE '{1}' AND datetime< DATE '{2}' )) inherits(trade);";

              result += string.Format("\n" + subTables, pointer.ToString("yyyy_MM_dd"), pointer.ToString("yyyy-MM-dd"), pointer.AddDays(1).ToString("yyyy-MM-dd"));
                
                //var subIndex = "CREATE INDEX trade_{0}_date_idx ON trade_{0} (asset, tindex(datetime, {1}));";

//                result += string.Format("\n" + subIndex, pointer.ToString("yyyy_MM"), (int) Candles.getResolutions().Keys.Min());

                pointer = pointer.AddDays(1);
            }

            return result;*/
            return null;
        }

        public override string getTriggers()
        {
            return null;
        }

        public override string getFunctions()
        {
            return null;            
        }
    }
}
