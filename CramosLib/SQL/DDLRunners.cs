using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    class DDLRunners : DDL
    {

        public DDLRunners()
        {

        }
      
        public override string getCreation()
        {
            var result  = @"


                                 DROP TABLE IF EXISTS plan cascade;
                                 CREATE UNLOGGED  TABLE IF NOT EXISTS plan (
                                    id serial primary key,
                                    tag varchar(64) not null,
                                    state int not null default 1,
                                    next bigint,
                                    label varchar(64),
                                    server varchar(64),
                                    runtype varchar(64),
                                    created timestamptz not null,
                                    updated timestamptz not null,
                                    finished timestamptz,

                                    size double precision not null default 0,
                                    workitems varchar(64)[] not null default '{}'::bigint[],
                                    datapoints double precision not null default 0,
                                    progress double precision not null default 0,
                                    context json,
                                    result json                                
                                  );

                                 DROP TABLE IF EXISTS run CASCADE;  
                                 CREATE UNLOGGED  TABLE IF NOT EXISTS run (
                                    id bigint not null primary key,
                            

                                    planid integer,
                                    processid bigint,
                                    workitems varchar(64)[] not null  default '{}',
                                                                                                                                    
                                    created timestamptz not null default now(), 
                                    updated timestamptz, 
                                    started timestamptz, 
                                    finished timestamptz,                                 

                                    runtype varchar(64),

                                    context json,
                                    result json,
                                                                                                  
                                    progress double precision not null default 0,
                                    datapoints bigint not null default 0,

                                    exitcode bigint,
                                    output text,
                                    counters json
                                  );";
      /*
        var traderun = @"
                            DROP TABLE IF EXISTS traderun;  
                            CREATE UNLOGGED  TABLE IF NOT EXISTS traderun (
                              <dynamic>
                              ) inherits(run);";
            

            result += this.deriveFromType<TradeRun>(traderun, false);

            var simRun = @"
                            DROP TABLE IF EXISTS simulationrun;  
                            CREATE UNLOGGED  TABLE IF NOT EXISTS simulationrun (
                              <dynamic>
                              ) inherits(traderun);";


            result += this.deriveFromType<SimulationRun>(simRun, false);

            var boilerRun = @"
                            DROP TABLE IF EXISTS boilerrun;  
                            CREATE UNLOGGED  TABLE IF NOT EXISTS boilerrun (
                              <dynamic>
                              ) inherits(run);";

            result += this.deriveFromType<BoilerRun>(boilerRun, false);

            var labelRun = @"
                              DROP TABLE IF EXISTS labelrun;  
                              CREATE UNLOGGED  TABLE IF NOT EXISTS labelrun (
                              <dynamic>
                              ) inherits(run);";

            result += this.deriveFromType<LabelRun>(labelRun, false);
      */
            result += @"
                              DROP TABLE IF EXISTS label;
                              CREATE UNLOGGED  TABLE IF NOT EXISTS label (
                              runid bigint not null,
                              tag timestamptz not null, 
                              direction integer not null, 
                              gain double precision not null,
                              potential double precision not null,
                              drawdown double precision not null,
                              duration double precision not null,
                              risk double precision not null,
                              primary key (tag, runid)  
                              );";


        result += @"
                              DROP TABLE IF EXISTS strategy cascade;
                              CREATE UNLOGGED  TABLE IF NOT EXISTS strategy (
                                  id bigint not null primary key,
                                  label varchar(128) not null, 
                                  source varchar(128),
                                  created timestamptz not null,
                                  updated timestamptz not null,
                                  strategy varchar(128) not null,
                                  models json not null,
                                  parameters json not null,
                                  pnl double precision not null default 0,
                                  launches integer not null default 0
                              );";


        result += @"
                              DROP TABLE IF EXISTS experiment cascade;
                              CREATE UNLOGGED  TABLE IF NOT EXISTS experiment (
                              id bigint not null primary key,                              
                              simid bigint not null,
                              strategy varchar(128) not null,
                              parameters json,
                              fees numeric not null, 
                              netpnl numeric not null, 
                              runtime double precision not null,
                              accuracy double precision not null default 0,
                              fitness double precision not null default 0,
                              description text
                              );";
            /*
             *  public long id { get; set; }
        public long scanid { get; set; }
        public string model { get; set; }
        public Params parameters { get; set; }
        public double coverage { get; set; }
        public decimal datapoints { get; set; }
        public decimal labels { get; set; }
        public double runtime { get; set; }
        public double accuracy { get; set; }
        public double trainsize { get; set; }
        public double testsize { get; set; }
        public string mldetails { get; set; }
        public string features { get; set; }
        public double fitness { get; set; }
        public string description { get; set; }*/

            result += @"
                              DROP TABLE IF EXISTS probe cascade;
                              CREATE UNLOGGED  TABLE IF NOT EXISTS probe (
                              id bigint not null primary key,                              
                              scanid bigint not null,
                              created timestamptz,
                              finished timestamptz,
                              model varchar(128) not null,
                              parameters json,

                              coverage double precision not null default 0, 
                              datapoints bigint not null default 0, 
                              labelclasses bigint not null default 0,
                              labels bigint not null default 0,
                              labelmean double precision not null default 0,
                              labelstd double precision not null default 0,
                              runtime bigint not null default 0,
                              splitmode varchar(64),
                              trainer varchar(64),
                    
                              mlaccuracy double precision not null default 0,
                              mlerror double precision not null default 0,                              
                              mlcfmatrix text,
                              
                              rndcfmatrix text,
                              rndaccuracy  double precision not null default 0,
                              rndavgf1  double precision not null default 0,
                              rndfitness double precision not null default 0,
                              
                              ccfmatrix text,
                              caccuracy  double precision not null default 0,
                              cavgf1  double precision not null default 0,
                              validatedscore  double precision not null default 0,

                              certaintymatrix  text,

                              cfitness  double precision not null default 0,
                              cerrorsum bigint not null default 0,
                              cerrorcount bigint not null default 0,
                              cerrormean double precision not null default 0,
                              cerrorstd double precision not null default 0,

                              predictioncfmatrix text,
                              predictionaccuracy  double precision not null default 0,
                              predictionavgf1  double precision not null default 0,
                              predictionerror double precision not null default 0,

                              predictionmean double precision not null default 0,
                              predictionstd double precision not null default 0,
                              predictionmax double precision not null default 0,
                              predictionmin double precision not null default 0,

                              trainsize bigint not null default 0,
                              testsize bigint not null default 0,
                              validationsize bigint not null default 0,
                              details text,
                              features text,
                              fitness double precision not null default 0,
                              hyperparms text,
                              certainty double precision not null default 0,

                              pnl double precision not null default 0,
                              netpnl double precision not null default 0,
                              fees double precision not null default 0,
                              positions bigint not null default 0,
                              wins bigint not null default 0,
                              losses bigint not null default 0 
                              kpi double precision
                              );";


            return result;
        }
        

        public override string getTriggers()
        {
            return null;
        }

        public override string getFunctions()
        {
            var result = @"create or replace function wiopen(pid bigint, pConsiderUnfinished boolean)
                            returns int language sql immutable as $$
                                
                                SELECT array_upper(workitems, 1)-coalesce(
                                (SELECT array_upper(array_union_agg(workitems), 1)
                                FROM run
                                WHERE planid = pid AND(finished is not null OR pConsiderUnfinished = true)),0)
                                FROM plan
                                WHERE id = pid;
                            $$;

                            create or replace function getplanstate(pid integer, finished integer, waiting integer, working integer)
                            returns int language sql immutable as $$                                
                                SELECT CASE WHEN wiopen(pid, false)= 0 THEN finished
                                            WHEN wiopen(pid, true)= 0 THEN working
                                            ELSE waiting
                                        END
                            $$;";

            return result;
        }
    }
}
