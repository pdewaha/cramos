using Cramos.Framework.Pipeline;
using Microsoft.ML.Tokenizers;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    class DDLOther : DDL
    {

        public DDLOther()
        {

        }


        public override string getCreation()
        {
            var result  = @"


                                 CREATE SEQUENCE IF NOT EXISTS cramosid;
                                 DROP TABLE IF EXISTS latencies CASCADE;
                                 CREATE TABLE IF NOT EXISTS latencies (                                    
                                    exchange varchar(128) not null,
                                    created timestamptz not null default now(),
                                    max double precision not null,
                                    min double precision not null,
                                    mean double precision not null,
                                    samples integer not null default 0
                                  );

                                 DROP TABLE IF EXISTS macros;
                                 CREATE TABLE IF NOT EXISTS macros (                                    
                                    key varchar(64) not null primary key,
                                    created timestamptz not null,
                                    command text not null                                 
                                  );


                                 DROP TABLE IF EXISTS console;
                                 CREATE TABLE IF NOT EXISTS console (                                    
                                    created timestamptz not null,
                                    mode varchar(64) not null,
                                    command text not null                                 
                                  );

                                 DROP TABLE IF EXISTS datasetsubscription;
                                 CREATE TABLE IF NOT EXISTS datasetsubscription (                                    
                                    id varchar(64) not null primary key,
                                    type varchar(64) not null,
                                    downloads boolean not null,
                                    historisation boolean not null,
                                    created timestamptz not null,
                                    enabled boolean not null,
                                    feeds varchar(64)[]
                                  );

                                 DROP TABLE IF EXISTS account;
                                 CREATE TABLE IF NOT EXISTS account (
                                    exchange varchar(64) not null,
                                    subaccount varchar(64) not null,
                                    quote varchar(64) not null,
                                    updated timestamptz not null,
                                    budget double precision not null,
                                    free double precision not null,
                                    maxleverage double precision not null,
                                    leverage double precision null,
                                    primary key (exchange, subaccount, quote)
                                  );



                                DROP TABLE IF EXISTS logentry;
                                 CREATE TABLE IF NOT EXISTS logentry (
                                  id serial primary key,
                                  datetime timestamp with time zone not null,
                                  mode int not null,
                                  level int not null,
                                  tag varchar(24) not null,
                                  message varchar(1048) not null,
                                  additional text
                                  );";

          
        result += @"
                              DROP TABLE IF EXISTS modelpackage cascade;
                              CREATE TABLE IF NOT EXISTS modelpackage (
                                  id bigint not null primary key,
                                  updated timestamptz not null,
                                  assets varchar(64)[],
                                  predictormodel varchar(64) not null,
                                  model varchar(64) not null,                              
                                  version integer not null,
                                  accuracy double precision not null,
                                  signature text not null                                  
                              );"
            ; 

            result += @"
                    DROP VIEW IF EXISTS scans;
                    CREATE VIEW scans AS
                    SELECT *, avgruntime * (1-avgprogress) as eta
                    FROM 
                    (
                            SELECT id,
                            (SELECT count(*) FROM probe where scanid = p.id) as probes,
                            (SELECT avg(EXTRACT(EPOCH FROM(coalesce(finished,now()) - created))) FROM run where planid in (SELECT id FROM plan where master = p.id) AND created is not null) as avgruntime,
                            (SELECT avg(progress) FROM run where planid in (SELECT id FROM plan where master = p.id)) as avgprogress
                            FROM plan as p
                            WHERE tag='Scan') as scans;";


            //featureimportance json not null,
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
