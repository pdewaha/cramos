using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    class DDLUpdates : DDL
    {

        public DDLUpdates()
        {

        }


        public override string getCreation()
        {

            /*
             * DROP TABLE IF EXISTS update CASCADE;
                            CREATE UNLOGGED  TABLE IF NOT EXISTS update (
                            id bigint not null primary key,
                            datetime timestamp with time zone not null,
                            tag varchar(64) not null,
                            rid uuid,
                            source bigint not null
                            );*/

            var result  = @"

                             DROP TABLE IF EXISTS orderupdate;
                             CREATE UNLOGGED  TABLE IF NOT EXISTS orderupdate (
                                  id bigint not null,
                                  datetime timestamp with time zone not null,
                                  rid uuid,
                                  source bigint not null,
                                  asset bigint not null,                      
                                  ordertype integer not null,
                                  state integer not null,
                                  side integer not null,
                                  price numeric,
                                  size numeric,
                                  remainingsize numeric,
                                  averageprice numeric,
                                  filledsize numeric,
                                  tp numeric, 
                                  sl numeric,
                                  account varchar(64)                            
                             ); 

                            DROP INDEX IF EXISTS update_ridx;
                            CREATE INDEX update_ridx on orderupdate (rid) WHERE rid is not null;";

            return result;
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
