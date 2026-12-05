using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    class DDLAsset : DDL
    {

        public DDLAsset()
        {

        }
 

        public override string getCreation()
        {
            /*                                lastsync timestamptz,
                                lastsocialsync timestamptz,
                                lastboiled timestamptz,*/

        var result = @"
                            DROP TABLE IF EXISTS rawasset CASCADE;
                            CREATE TABLE  IF NOT EXISTS  rawasset (         
                                id varchar(128) not null primary key,
                                symbol varchar(64) not null,
                                exchange varchar(64) not null,
                                type varchar(64) not null,
                                start timestamptz,
                                stop timestamptz,*-
                                datastart timestamptz,
                                datastop timestamptz,
                                historisation boolean not null,
                                downloads boolean not null,
                                feeds varchar(64)[],
                                compilation boolean not null,
                                state integer not null default 0,
                                snapshot timestamptz,
                                errors text
                            );";    

            result += @"
                            DROP TABLE IF EXISTS asset CASCADE;
                            CREATE TABLE  IF NOT EXISTS  asset (
	                            id bigint not null primary key,
	                            symbol varchar(32) not null,
	                            coin varchar(32) not null,
                                quote varchar(32) not null,
	                            name varchar(64),
	                            exchange varchar(64) not null,
	                            flags integer not null default 0,
	                            created timestamptz,
	                            updated timestamptz,
	                            strategy varchar(64),
                                sources integer not null default 0,
                                infrastructure varchar(64),
                                slug varchar(64),
                                minimum timestamptz,
                                maximum timestamptz,
                                type int not null,
                                quoteprecision numeric, 
                                baseprecision numeric,
                                priceprecision numeric,
                                makerfee numeric,
                                takerfee numeric,
                                   
	                            rawdatastart timestamptz,
	                            rawdatastop timestamptz,
                                compilationstate integer,
                                errors text,

                                unique(exchange, symbol)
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

