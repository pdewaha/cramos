using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    class DDLExchange : DDL
    {

        public DDLExchange()
        {

        }


        public override string getCreation()
        {
            
            var result  = @"DROP TABLE IF EXISTS exchangeorder;
                                  CREATE UNLOGGED  TABLE IF NOT EXISTS exchangeorder (
                                  id bigint not null primary key,
                                  account varchar(64),                                  
                                  asset bigint,
                                  rid uuid,                      
                                
                                  updated timestamp with time zone not null default now(),                                  
                                  created timestamp with time zone not null default now(),
                                  
                                  type integer not null,
                                  state integer not null,
                                  direction integer not null,

                                  price numeric,   
                                  trailingstop numeric,
                                  size numeric,

                                  remaining numeric,
                                  flags bigint not null default 0,

                                  tp numeric,
                                  sl numeric                                    
                              );

                            CREATE index exchangeorder_pid on exchangeorder (asset, id) WHERE id is not null;
                            CREATE index exchangeorder_rid on exchangeorder (asset, rid);
                            CREATE index exchangeorder_price on exchangeorder (asset, price);";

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
