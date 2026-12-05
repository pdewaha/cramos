using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    class DDLPosition : DDL
    {

        public DDLPosition()
        {

        }


        public override string getCreation()
        {
            /*
            var result  = @" DROP TABLE IF EXISTS position;
                             CREATE UNLOGGED  TABLE IF NOT EXISTS position (
                                  id bigint not null primary key,
                                  asset bigint not null,
                                  account varchar(64),
                                  runid bigint not null,

                                  created timestamp with time zone not null default now(),                                  
                                  finished timestamp with time zone,                                  
                                  updated timestamp with time zone not null default now(),
                                  
                                  direction int not null,
                                  state int not null, 

                                  price numeric,
                                  size numeric,

                                  sl numeric,                                  
                                  tp numeric,                                  
                                  mstop numeric,   

                                  closedsize numeric not null default 0,
                                  closeprice numeric,
                                  
                                  leverage numeric not null default 1,
                                  cost numeric not null,
                                  
                                  opentype integer not null
                                  );";*/
            var result = @" DROP TABLE IF EXISTS pnl;
                             CREATE UNLOGGED  TABLE IF NOT EXISTS pnl (
                                  runid bigint not null,
                                  asset bigint not null,
                                  account varchar(64),

                                  created timestamp with time zone not null default now(),                                  

                                  leverage numeric not null,
                                  wrapup boolean,

                                  direction int not null,

                                  size numeric not null default 0,
                                  maxdrawdown numeric not null default 0,
                                  price numeric not null default 0,                                  
                                  pnl numeric not null default 0,                                  
                                  maxcost numeric not null default 0,
                                  fees numeric,
                                  unrealized numeric not null default 0
                                  );";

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
