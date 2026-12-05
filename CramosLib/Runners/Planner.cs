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
    public class Planner : Cramos
    {
        protected Dictionary<long, Plan> plans;
        protected List<Run> runs;
        private int executions;

        public Planner(Options pOptions) : base(MODE.PLANNER, pOptions)
        {
            this.plans = new Dictionary<long, Plan>();
            this.runs = new List<Run>();
        }


        async override public Task<bool> start()
        {
            if (await base.start() == false)
                return false;

            try
            {
                if (await this.assets.preloadAssets(false, false) == false)
                    Log.warning("ASSETS", "Couldn't load assets, ignoring");

                this.setMute(true);

                await this.mod<Processes>().start();

                Log.info("PLANNER", "Looking for jobs");

                this.mod<Cron>().add(Cron.INTERVAL.Second, reload);

                //    this.mod<Cron>().add(Cron.INTERVAL.FifteenSeconds, writePlanProgress, "PlanProgressWriter");


                this.mod<Konsole>().startInput();
/*                if (this.getOptions().command != null)
                    this.executeCommandLine(this.getOptions().command);*/
            }
            catch (Exception e)
            {
                Log.error("CONSOLE", "Exception during start on CONSOLE (" + e.Message + ")", e);
            }
            finally
            {
            }

            return true;
        }
     

        private void triggerPlan(Plan pPlan)
        {
            try
            {
                Run run = null;
                try
                {
                  //  Log.console("PLAN triggered with workitems (" + pPlan.data.workitems.limit(99) + ")");
                    run = pPlan.spawnRun();
                    if (run == null)
                        throw new Fail("Run spawn error");

                    this.runs.Add(run);

                }
                catch (Exception e)
                {
                    Log.error("RUNNER", "Spawn run on (" + pPlan.ToString() + ") threw error (" + e.Message + ")", e);

                    Counters.get().RunFails++;
                    pPlan.planFinished(Plan.STATE.FAILED, e.Message);

                    return;
                }

                Log.info("PLANNER", "Executing runner (" + run.ToString() + ")");

                Counters.get().RunExecutions++;

                if (this.mod<Processes>().request(run, true) == false)
                {
                    this.handleError(pPlan, run).GetAwaiter().GetResult();
                }

                this.enableParallelization(pPlan);
            }
            finally
            {
                
            }
        }
        
        private void removeRunByPlan(long pID)
        {
            this.runs = this.runs.Where(x=>x.planid!=pID).ToList();
        }

        private void removeRunByRunId(long pID)
        {
            this.runs = this.runs.Where(x => x.id != pID).ToList();
        }


        private void enableParallelization(Plan pPlan)
        {
            var sql = @" 
                            UPDATE plan 
                            SET state = @waiting 
                            WHERE id=@id
                                  AND coalesce((SELECT count(*) FROM run WHERE planid=@id AND finished is null LIMIT 1),0)<@concurrentlimit
                                  AND wiopen(@id, true) > 0";

            var newState = this.db.Scalar<int?>(sql, new { waiting = (int) Plan.STATE.WAITING, id = pPlan.getID(), concurrentlimit = pPlan.getMaximumConcurrency() });

            if (newState.HasValue)
                Log.debug("RUNNER", "After concurrency optimization, plan ("+pPlan.getID()+") received state ("+((Plan.STATE) newState).ToString()+")");
        }

        async private Task handleError(Plan pPlan, Run pRun)
        {
            pRun.exitcode = (int)Exit.CODES.SPAWN_ERROR;
            pRun.output = "Planner couldn't request execution";

            this.db.upsert<Run>(pRun);

            pPlan.runFinished(pRun);
            pPlan.planFinished(Plan.STATE.FAILED, "Run execution error");
            this.removeRunByPlan(pPlan.getID());
        }

        private int getFreeCapacity()
        {
            return Math.Max(0, this.getOptions().capacity - this.mod<Processes>().getWorkerLoad());
        }

        private void cleanPlans()
        {
            if (this.plans.Count() == 0)
                return;

            var ids = this.plans.Keys.ToArray();

            var sql = @"
                            SELECT id
                            FROM plan 
                            WHERE state in (@finished, @failed, @killed) and id in ({0})";


            var obselete = this.db.Query(string.Format(sql, string.Join(',', ids)), new { finished = (int)Plan.STATE.FINISHED, failed =(int) Plan.STATE.FAILED, killed=(int)Plan.STATE.STOPPED});
            if (obselete.Count() == 0)
                return;

            foreach (var k in obselete)            
                if (this.plans.ContainsKey(k.id))
                    this.plans.Remove(k.id);

            Log.info("RUNNER", "Remove ("+obselete.Count()+") plans");
        }

        private void reload()
        {
            try
            {
                this.cleanPlans();

                var capacity = this.getFreeCapacity();
                if (capacity == 0)
                    return;

                var planData = this.dequeueWaiting();
                if (planData == null)
                    return;

                var plan = getPlan(planData.id, planData);

                Log.info("PLANNER", "Found plan to execute (" + plan.ToString() + "), with free capacity of (" + capacity + ") on (" + this.machine + ")");

                this.triggerPlan(plan);

            }
            catch (Exception e)
            {
                Log.error("PLANNER", "Exception during planner reload (" + e.Message + ") on runid ("+this.getRunID()+")", e);
            }
        }

        private Plan getPlan(long pID, PlanData pData)
        {
            if (this.plans.ContainsKey(pID)==false)
                this.plans.Add(pID, Plan.load(pID, pData));

           return this.plans[pID];
        }


        private PlanData dequeueWaiting()
        {

            var sql = @"
                            UPDATE plan
                            SET state=@working
                            WHERE id = (SELECT id FROM plan WHERE state=@waiting AND ((server is null and @designation=false) or lower(server)=lower(@server)) LIMIT 1 FOR UPDATE SKIP LOCKED)
                            RETURNING *";

            var designation = this.getOptions().designated;
            var result = this.db.getFirst<PlanData>(sql, new { designation = designation, working = (int)Plan.STATE.WORKING, waiting = (int)Plan.STATE.WAITING, server = this.getLabel()?.ToLower() ?? this.getMachine().ToLower() });
            /*
            if (result!=null)
                result.context._resetModified();
            */
            return  result;
        }



        public override bool receiveUpdate(iUpdate pUpdate)
        {
            if (base.receiveUpdate(pUpdate) == false)
                return false;

            if (pUpdate is PlanKillRequest)
            {
                var update = pUpdate as PlanKillRequest;

                Log.info("PLANNER", "Received plan kill request for ("+update.planID+")");

                if (this.plans.ContainsKey(update.planID))
                {
                    var count = 0;
                    foreach (var run in this.runs.Where(x => x.planid == update.planID))
                    {
                        this.mod<Cluster>().request(NodeUpdate.TYPE.KILL, run.id.ToString());
                        count++;
                    }


                    Bus.notify(new BroadcastUpdate(Cramos.RealNow(), "Killed (" + count + ") runs for plan (" + update.planID + ") on (" + this.machine + ")")/*, true, false*/);
               }
            }

            if (pUpdate is RunUpdate)
            {
                var update = pUpdate as RunUpdate;

                if (update.run.finished.HasValue && update.isLocal())
                {
                    var plan = this.getPlan(update.run.planid, null);
                    if (plan != null)
                    {
                        plan.runFinished(update.run);
                        this.db.execute("UPDATE plan set result =@result WHERE id=@id", new { result = plan.data.result, id = plan.getID() });

                        if (update.run.exitcode!=0 && update.run.exitcode!=(int)Exit.CODES.USER_REQUEST)
                            Counters.get().RunFails++;
                    }

                    this.removeRunByRunId(update.run.id);
                }
            }

            if (pUpdate is PlanUpdate && pUpdate.isLocal())
            {
                var update = pUpdate as PlanUpdate;

                Konsole.info(pUpdate.ToString(), Konsole.TYPE.CLUSTER, ConsoleColor.Magenta);
            }


            return true;
        }

        public override string getDescription()
        {
            return "Free capactiy (" + this.getFreeCapacity() + ") with ("+Counters.get().RunExecutions+ ") executions done"; 
        }

        public override NodeUpdate getActivityDescription()
        {
            return new NodeUpdate(NodeUpdate.TYPE.UPDATE)
            {
//                datapoints = this.run.datapoints,
                progress = null,
                planid = null,
            };
        }
    }
}
