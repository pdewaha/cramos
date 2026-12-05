using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    class DDLReports : DDL
    {

        public DDLReports()
        {

        }
      
        public override string getCreation()
        {
            var result = "";

            var preport = @"
                            DROP TABLE IF EXISTS tradingreport cascade; 
                            CREATE UNLOGGED TABLE IF NOT EXISTS tradingreport (
                              <dynamic>
                              );";


            result += this.deriveFromType<TradingReport>(preport, true);

            var aggreport = @"
                            DROP TABLE IF EXISTS synthesisreport cascade; 
                            CREATE UNLOGGED TABLE IF NOT EXISTS synthesisreport (
                              <dynamic>
                              );";

            result += this.deriveFromType<SynthesisReport>(aggreport, true);


            return result;

            result += @"
                            DROP VIEW IF EXISTS experimentreports; 
                            CREATE VIEW experimentreports AS
                            SELECT experiment.id, experiment.accuracy as modelaccuracy, experiment.strategy, experiment.parameters, experiment.counters, asset.symbol, performancereport.*
                            FROM experiment
                            LEFT JOIN performancereport ON (experiment.id=performancereport.experiment)
                            LEFT JOIN asset ON (performancereport.asset = asset.id)
                            ORDER BY id DESC;";

            result += @"
                                DROP VIEW IF EXISTS performancereports; 
                                CREATE VIEW performancereports AS
                                SELECT plan.tag, asset.symbol, performancereport.*, run.counters, run.exitcode
                                FROM performancereport
                                LEFT JOIN run ON (run.id=performancereport.experiment)
                                LEFT JOIN asset ON (performancereport.asset = asset.id)
                                LEFT JOIN plan ON (planid=plan.id)
                                ORDER BY run.id, asset.symbol DESC;";


            result += @" CREATE OR REPLACE VIEW latenciesreport AS
                            SELECT exchange, date_trunc('hour', created) as created, max(max), min(min), sum(samples), avg(mean)
                                FROM latencies
                                GROUP BY exchange, date_trunc('hour', created)
                                ORDER BY created DESC;";
                       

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
