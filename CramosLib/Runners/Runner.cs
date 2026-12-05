using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using CryptoExchange.Net.Authentication;
using Dapper;
using Newtonsoft.Json;

// https://github.com/JKorf/FTX.Net

namespace Cramos
{
    public class Runner : Cramos
    {
        private Run run;
        private Plan plan;


        public Runner(Options pOptions) : base(MODE.RUNNER, pOptions)
        {
        }


        async override public Task<bool> init()
        {

            if (await base.init() == false)
                return false;

            if (this.getOptions().runid.HasValue == false)
                this.exit(Exit.CODES.INIT_ERROR, "No runid specified");

            this.run = this.db.loadRun(this.getOptions().runid.Value);

            if (this.run != null)
                this.plan = Plan.load(this.run.planid);

            if (this.run == null || this.plan == null)
                this.exit(Exit.CODES.INIT_ERROR, "Couldn't find execution plan");

            this.mod<Exchanges>().setExchanges(this.plan.getExchanges() ?? base.mod<Exchanges>().getExchanges());
        
            return true;
        }
    
        public void writeRunProgress()
        {
            try
            {                
                this.run.counters = Counters.get();

                var sql = @"
                            UPDATE run 
                                SET updated=now(), progress=@progress, datapoints=@datapoints, counters=@counters 
                                WHERE id =@id";

                this.db.execute(sql, new { id = this.run.id, progress = this.run.progress, datapoints = this.run.datapoints, counters=this.run.counters });
                /*
                sql = @"    
                            UPDATE plan
                                SET datapoints = runs.datapoints, progress = runs.progress * runs.count / size, updated = now()
                                FROM(
                                    SELECT planid, sum(datapoints) as datapoints, avg(CASE WHEN exitcode = 0 AND finished is not null THEN 1 ELSE run.progress END) as progress, sum(array_upper(workitems, 1)) as count
                                    FROM run
                                    WHERE finished is null OR finished  > now() - interval '31 days'
                                    GROUP BY run.planid
                                ) as runs WHERE plan.id = runs.planid AND plan.id=@id AND plan.size > 0";*/

                sql = @"    
                            UPDATE plan
                                SET datapoints = runs.datapoints, progress = runs.count / size, updated = now()
                                FROM(
                                    SELECT planid, sum(datapoints) as datapoints, avg(CASE WHEN exitcode = 0 AND finished is not null THEN 1 ELSE run.progress END) as progress, sum(array_upper(workitems, 1)) as count
                                    FROM run
                                    WHERE finished is null OR finished  > now() - interval '31 days'
                                    GROUP BY run.planid
                                ) as runs WHERE plan.id = runs.planid AND plan.id=@id AND plan.size > 0";

                this.db.execute(sql, new { id = this.plan.getID() });

                this.plan.reportProgress();

            } finally {
               // db.connection.Dispose();
            }
        }


        public Plan getPlan()
        {
            return this.plan;
        }

        public Run getRun()
        {
            return this.run;
        }

        async override public Task<bool> start()
        {
            if (await base.start() == false)
                return false;        


            try
            {
                // Recreate accessor (due to plan override)
                this.plan.runProcessActivated(this.run);

                new Thread(async () =>
                {

                    try
                    {
                        this.mod<Cron>().add(this.isTest() ? Cron.INTERVAL.FifteenSeconds : Cron.INTERVAL.FiveMinutes, writeRunProgress, "RunProgressWriter");
                 
                        Bus.notify(new RunUpdate(RunUpdate.STATE.STARTED, run));
                        /*
                        if (this.run.context.label != null)
                            this.name = this.run.context.label;
                        */
                        if (await this.plan.executeRun(this.run) == false)
                            throw new Fail("Run execution failed");

                        if (this.plan.exitOnFinished)
                            this.exit(Exit.CODES.OK, "Run finished");

                    }
                    catch (Exception e)
                    {
                        this.run.result.addError("GENERAL", e.Message);

                        Log.error("RUNNER", "Exception on runner (" + this.GetType().Name + ") with (" + e.Message + ")", e);

                        this.exit(Exit.CODES.RUNNER_ERROR, "Run error on (" + this.plan.GetType() + ")");
                    }

                }).Start();


            }
            catch (Exception e)
            {
                Log.error("IMPORTER", "Exception during start on IMPORTER (" + e.Message + ")", e);
                this.exit(Exit.CODES.EXCEPTION);
            }
            finally
            {

            }

            this.wait();

            return true;
        }


        public override void exit(Exit.CODES pExitCode, string pOptionalMessage = null, Action pCB = null, bool pBlock=false)
        {
            if (pExitCode != Exit.CODES.OK && this.run!=null)
                this.run.result.addError(this.getLabel(), "Exit (" + pExitCode + ") " + (pOptionalMessage ?? ""));

            base.exit(pExitCode, pOptionalMessage, pCB, pBlock);
        }
        async public override Task close()
        {
            await base.close();

            this.mod<Counter>().dumpCounters(true);        

            if (this.plan != null && this.run != null)
            {
                this.writeRunProgress();
                this.plan.runProcessEnding(this.run);
                this.run.counters = Counters.get();
                this.db.upsert<Run>(this.run);
            }

        }


        public override bool receiveUpdate(iUpdate pUpdate)
        {
            if (base.receiveUpdate(pUpdate) == false)
                return false;

#if !RELEASE
            using (crono.start("PlanReceiveUpdate"))
            {
#endif
                this.plan.receiveUpdate(pUpdate);
#if !RELEASE
            }
#endif

            return true;
        }

        public override NodeUpdate getActivityDescription()
        {

            //Log.console("Sending nodeupdate with datpaoints " + this.run.datapoints);

            return new NodeUpdate(NodeUpdate.TYPE.UPDATE)
            {
                datapoints = this.run.datapoints,
                progress = this.run.progress,
                planid = this.plan.getID(),
            };
        }

        public override string getDescription()
        {
            if (this.plan == null || this.run==null)
                return "Runner without a plan or run, yet ";

            var result = this.plan.getDescription().GetAwaiter().GetResult();
            if (result != null)
                return result;

            return "Running ("+this.plan.GetType().Name+") and workitems ("+ this.run.workitems.limit(4) + ") having progress ("+this.run.progress.Percent()+")";
        }
    }
}
