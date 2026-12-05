using DapperExtensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using static Slapper.AutoMapper;

namespace Cramos
{
    abstract public class Plan : co, IReceivable, IDataReceivable
    {
        public enum STATE
        {
            DISABLED, QUEUED, WAITING, WORKING, FINISHED, FAILED, STOPPED
        };

        protected bool logProgress;

        protected Run run;

        public PlanData data;

        protected Assets assets { get { return Cramos.get().getAssets(); } set { Cramos.get().setAssets(value); } } 
            


       
        private crono crono;
        public bool exitOnFinished;
        protected Speed speedmeter;

        public Plan()
        {
            this.speedmeter = new Speed(3);
            this.logProgress = true;

        }

        public void setLogProgress(bool pEnabled)
        {
            this.logProgress = pEnabled;
        }

        public long getID()
        {
            return this.data.id;
        }
        public int getActiveRuns()
        {
            return this.db.Scalar("SELECT count(*) FROM run WHERE planid=@planid AND finished is null", new { planid = data.id }) ?? 0;
        }

        /*
        async public Task<bool> isComplete()
        {
            return (await this.getProgress() - await this.getActiveRuns()) >= this.assets.Count();
        }


        async public Task<int> getProgress()
        {
            return await this.db.Scalar("SELECT progress FROM plan WHERE id=@planid", new { planid = data.id }) ?? 0;
        }
        */

        public Plan.STATE getState()
        {
            return (Plan.STATE)this.db.Scalar("SELECT state FROM plan WHERE id=@planid", new { planid = data.id });
        }

        public bool runnerExists(Plan pPlan)
        {
            var active = this.db.Scalar<int?>("SELECT count(*) FROM plan WHERE tag=@tag AND finished is null AND id != @id AND updated > now() - interval '10 mins'", new { tag = pPlan.GetType().Name, id = pPlan.getID() });

            Log.info("PLANNER", "Have (" + active + ") runner existing for (" + pPlan.GetType().Name + ")");

            return active > 0;
        }

         
        // OK, called when plan is setup
        public virtual bool created()
        {
            this.assets = new Assets(new AssetPolicy(this.data.context.workitems));

            return this.assets.preloadAssets(false, false).GetAwaiter().GetResult();
        }

        public int getWorkItemCount()
        {
            return this.data.workitems.Count();
        }

        public string popWorkItem()
        {
            return (this.popWorkItems())?.First();
        }

        public virtual void reportProgress()
        {

            var metadata = speedmeter.getSpeed(this.run.datapoints);
            if (metadata == null)
                return;

            var reportElapsed = metadata.Value.elapsed; // this.lastProgressInvocation.HasValue ? (Cramos.RealNow() - this.lastProgressInvocation.Value).TotalSeconds : 0;
            var throughput = metadata.Value.throughput; // this.lastProgressReportDatapoints.HasValue ? (((this.run.datapoints) - (double)this.lastProgressReportDatapoints.Value) / ((double)reportElapsed)) : 0d;

            /*var elapsed = (Cramos.RealNow() - this.run.created).TotalSeconds;
            var etaSeconds = this.run.progress > 0 ? (int)Math.Floor(elapsed * ((1d / this.run.progress) - 1)) : 0;
            var eta = this.run.progress > 0 ? new TimeSpan(0, 0, etaSeconds) : new TimeSpan(24, 0, 0);*/

            if (this.logProgress)
                Log.trace("RUN", "Run (" + this.run.id + ") of type (" + this.GetType().Name + ") progressed (" + this.run.progress.Percent() + ") with (" + (throughput.R(0)) + "dp/s)");

        }

        public void setRunProgress(DateTimeOffset pTS, long pAdditionnalDataPoints)
        {
            if (this.run.context.start.HasValue && this.run.context.stop.HasValue)
                this.setRunProgress(setRunProgress(pTS), pAdditionnalDataPoints);
        }

        public double setRunProgress(DateTimeOffset pTS)
        {
            return this.run.context.start.HasValue && this.run.context.stop.HasValue ? ((double)(pTS - this.run.context.start.Value).TotalSeconds) / ((double)(this.run.context.stop.Value - this.run.context.start.Value).TotalSeconds) : 0;
        }

        public void setRunProgress(double pProgress, long pAdditionnalDataPoints)
        {
            this.run.datapoints += pAdditionnalDataPoints;
            this.run.progress = pProgress;
        }

        public bool registerError(Dictionary<string, string> pErrors)
        {
            foreach (var item in pErrors)
                this.registerError(item.Key, item.Value);

            return true;
        }

        public bool registerError(string pObject, string pError)
        {
            this.run.result.errors.Add("[" + pObject + "] " + pError);

            return true;
        }

        public bool registerResult(string pError)
        {
            this.run.result.messages.Add(pError);

            return true;
        }

        async protected Task<Assets> getAssetsFrom(Run pRun, DateTimeOffset? pOptionalSyncPoint=null, bool pForceCoherence = true)
        {
            this.assets = this.assets.getUsingPolicy(pRun.workitems);
            if (this.assets == null)
                throw new Fail("No assets found");

            if (pOptionalSyncPoint.HasValue && await this.assets.loadAssets(pOptionalSyncPoint.Value, pForceCoherence) == false)
                throw new Fail("Couldn't load assets");

            this.cramos.setAssets(this.assets);

            return this.assets;
        }

        public Asset popAsset(bool pFilterDefect = true)
        {
            var result = (this.popAssets(1, pFilterDefect));

            return result.Count() == 0 ? null : result?.First();
        }

        public virtual List<Asset> popAssets(int? pCount = null, bool pFilterDefect=false)
        {
            var items = popWorkItems();
            if (items == null)
                return null;

            var result = this.assets.getUsingPolicy(items).getSelected(Asset.FLAGS.WHITELISTED).Where(x=>x.isSane || pFilterDefect==false).ToList();

            var output = result.Take(Math.Min(result.Count, pCount ?? 9999999)).ToList();

            return output;
        }

        public List<string> popWorkItems()
        {
            return (this.db.Scalar<string[]>("SELECT array_diff(workitems, (SELECT coalesce(array_agg(workitems), '{}') FROM run WHERE planid::integer=@id)) FROM plan WHERE id=@id", new { id = (int)data.id })).ToList();
        }


        // Invoked by user
        public virtual bool start(params Plan[] pQueuedPlans)
        {
            Konsole.info("Starting plan (" + this.GetType().Name + ")", Konsole.TYPE.CLUSTER);

            var plans = new List<Plan>() { this };
            plans.AddRange(pQueuedPlans);

            for (var i = 0; i < plans.Count; i++)
                plans[i].setNextandState(i == 0 ? STATE.WAITING : STATE.QUEUED, i < plans.Count - 1 ? plans[i + 1].getID() : null);

            return true;
        }

        public virtual bool queue()
        {
            Konsole.info("Starting plan (" + this.GetType().Name + ")", Konsole.TYPE.CLUSTER);

            this.setState(STATE.QUEUED);

            return true;
        }

        // Should be called from planer, and use runner to execute.
        public virtual Run spawnRun()
        {
            Log.info("PLAN", "Spawn of run invoked for plan (" + this.GetType().Name + ")");

            if (this.data.context.unique && this.runnerExists(this))
                throw new Fail("Runner already active");

            return new Run();
        }

        // Ok called from runner
        async public virtual Task<bool> executeRun(Run pRun)
        {
            Log.info("PLAN", "Run confirmed start (" + pRun.id + ") for plan (" + this.GetType().Name + ") having (" + pRun.workitems.Count() + ") workitems");
            
            pRun.result.Clear();
            this.cramos.setMute(pRun.context.verbose == false);

            return true;
        }

        // OK called from runner
        public virtual bool runProcessActivated(Run pRun)
        {
            Log.trace("PLAN", "Process activated on run (" + pRun.id + ") for plan (" + this.GetType().Name + ")");

            this.run = pRun;
            this.run.started = Cramos.RealNow();
            this.db.upsert<Run>(pRun);
            this.crono = crono.start("RunCrono");

            return true;
        }

        // OK called from runner
        public virtual bool runDatasetFinished(Run pRun)
        {
            Log.info("PLAN", "#################################################################################################");
            Log.info("PLAN", "DataSet finished for run (" + pRun.id + ") for plan (" + this.GetType().Name + ")");

            return true;
        }

        // Ok called from runner
        public virtual bool runProcessEnding(Run pRun)
        {
            Log.info("PLAN", "Process finished for run (" + pRun.id + ") for plan (" + this.GetType().Name + ") taking (" + crono.getPrettyRuntime() + ") with average (" + pRun.getDPS().R(0) + ") dp/s");

            return true;
        }

        // Ok called from planner 
        public virtual bool runFinished(Run pRun)
        {
            this.data.result.merge(pRun.result);

            Konsole.info("Run ("+pRun.runtype+":" + pRun.id + ") finished after (" + Utils.TimeSpanToLiteral(pRun.getElapsed()) + ") with exit code (" + pRun.exitcode + ") and (" + pRun.datapoints.R() + ") dp, averaging (" + pRun.getDPS().R(0) + ") dp/s, ("+(pRun.result.getFirstMessage() ?? "no message")+")", Konsole.TYPE.CLUSTER);

            if (pRun.exitcode != 0)
            {
                Log.debug("RUNNER", pRun.output);
                planFinished(pRun.exitcode == (int) Exit.CODES.USER_REQUEST ? STATE.STOPPED : STATE.FAILED, "Run exit (" + pRun.exitcode + "): " + (pRun.result.getFirstError() ?? "<unknown>"));

                return false;
            }

            var newState = this.checkAndSetState();
            if (newState.HasValue)
                Log.info("RUNNER", "Run finished with plan state (" + (newState.Value).ToString() + ")");

            if (newState == Plan.STATE.FINISHED)
                planFinished(Plan.STATE.FINISHED, pRun.result.getFirstError());

            return true;
        }


        public virtual bool planFinished(STATE pState, string pMessage = null)
        {
            Log.info("PLAN", "Plan finished (" + this.GetType().Name + ")");

            if (pState == STATE.FAILED)
            {
                Counters.get().PlansFailed++;
                this.data.result.addError("GENERAL", pMessage);
            }   else
                Counters.get().PlansExecuted++;

            this.data.state = (int)pState;

            this.db.execute("UPDATE plan set state=@state, result = @result, finished=now() WHERE id = @id", new { result = this.data.result, state = (int)this.data.state, id = this.getID() });

            var planData = this.db.getFirst<PlanData>("SELECT * FROM plan WHERE id=@id", new { id = this.getID() });

            if (planData != null)
            {
                this.data = planData;

                var message = (pMessage ?? this.data.result.getFirstError()) ?? this.data.result.getFirstMessage();
                var update = new PlanUpdate(Cramos.RealNow(), this.getID(), this.getState(), this.GetType().Name, (long)this.getElapsed().TotalSeconds, this.data.datapoints, message);


                //Bus.notify(new BroadcastUpdate(Cramos.RealNow(), "Planner sending notification about plan finished fromn ("+this.cramos.machine+")"));

                Bus.notify(update);


                if (this.data.next.HasValue)
                {
                    if (pState == Plan.STATE.FINISHED)
                    {
                        Log.info("PLANNER", "Plan finished successfully and got (" + this.data.next.Value + ") successor, launching next plan");

                        var next = Plan.load(this.data.next.Value);
                        if (next != null)
                            next.setState(STATE.WAITING);

                    }
                    else
                        Log.info("PLANNER", "Plan finished with errors but got (" + this.data.next.Value + ") successor, ignoring next plan");
                }

                if (planData.context.report != null)
                    new PlanReporter().report(this, planData);
            }

            

            return true;
        }

        public double getDPS()
        {
            return (this.getElapsed().TotalSeconds == 0) ? 0 : this.data.datapoints / this.getElapsed().TotalSeconds;
        }

        public TimeSpan getElapsed()
        {
            return (this.data.finished ?? Cramos.RealNow()) - this.data.created;
        }

        public void setContext(long pID, PlanData pData)
        {
            this.data = pData;
        }
        protected bool setNextandState(Plan.STATE pState, long? pNext)
        {
            var sql = "UPDATE plan set state = @state, next=@next WHERE id = @id";

            if (this.data != null)
            {
                this.data.state = (int)pState;
                this.data.next = pNext;
            }

            return this.cramos.db.execute(sql, new { state = (int)pState, id = this.data.id, next = this.data.next }) > 0;
        }


        protected bool setState(Plan.STATE pState, string pCondition = null)
        {
            var sql = "UPDATE plan set state = @state WHERE id = @id " + (pCondition != null ? "(" + pCondition + ")" : "");

            if (this.data != null)
                this.data.state = (int)pState;

            return this.cramos.db.execute(sql, new { state = (int)pState, id = this.data.id }) > 0;
        }

        protected Plan.STATE? checkAndSetState()
        {
            var sql = @"
                            UPDATE plan 
                            SET state = getplanstate(@id, @finished, @waiting, @working)
                            WHERE id = @id
                            RETURNING state";

            var parms = new { id = (int)this.getID(), finished = (int)Plan.STATE.FINISHED, working = (int)Plan.STATE.WORKING, waiting = (int)Plan.STATE.WAITING };

            var result = this.cramos.db.Scalar<long?>(sql, parms);

            return result.HasValue ? (Plan.STATE)result.Value : null;
        }

        public double getMaximumConcurrency()
        {
            return Math.Max(1d, this.data.context.workers);
        }


        /*
        async override public Task<bool> start()
        {
            try
            {
                if (await base.start() == false)
                    return false;

                Log.info("RUNNER", "DB files will be stored in (" + this.options.folder + ")");

                try
                {
                    if (await this.loadAssets(this.getOptions().start, false, this.getOptions().needSynchronize()) == false)
                        this.exit(Exit.CODES.START_ERROR, "Couldn't load assets");

                    if (assets.Count(true) == 0)
                    {
                        Log.info("RUNNER", "Workset to compile data for is empty");
                        this.exit(Exit.CODES.NO_ASSETS, "No data to compile for");
                    }

                    await this.execute((int)this.getOptions().runid.Value);
                }
                catch (Exception e)
                {
                    Log.error("RUNNER", "Error during leech (" + e.Message + ")", e);
                }

            }
            catch (Exception e)
            {
                Log.error("IMPORTER", "Exception during start on IMPORTER (" + e.Message + ")", e);
                this.exit(Exit.CODES.EXCEPTION);
            }
            finally
            {

            }

            return true;
        }
        */

        public virtual Dictionary<ExchangeClient.EXCHANGE, ExchangeClient> getExchanges()
        {
            return Cramos.get().mod<Exchanges>().getExchanges();
        }


        async public virtual Task<string> getDescription()
        {
            return null; //return "Runner (" + this.GetType().Name + ") with name (" + (this.cramos.getName() ?? "NoName") + ") on machine (" + Cramos.get().machine + ")";
        }



        public virtual void receiveData(Asset pAsset, EXU pUpdate)
        {

        }


        public virtual bool receiveUpdate(iUpdate pUpdate)
        {
             

        

            return true;
        }



        public static Plan load(long pID, PlanData pData = null)
        {

            var data = pData ?? Cramos.get().db.loadPlanData(pID);
            if (data == null)
                return null;

            if (Utils.classExists<Plan>(data.tag) == false)
                return null;

            var plan = Utils.getInstance<Plan>(data.tag);

            if (plan == null)
                return null;

            plan.setContext(data.id, data);

            plan.created();

            return plan;
        }

        public override string ToString()
        {
            return this.GetType().Name + "  (" + (this.data.label ?? "Anonymous") + "/" + this.getID() + ") with master ("+(this.data.master.HasValue ? this.data.master : "empty")+")";
        }

        public static Plan spawn<T>(Assets pAssets, Params pContext) where T : Plan, new()
        {
            var context = pContext ?? new Params();
            context.workitems = pAssets.getSelected().ToSymbols();

            return spawn<T>(context);
        }

        public virtual DB createDBAccessor()
        {
            return null;
        }

        public static Plan spawn<T>(Params pContext, string pLabel = null) where T : Plan, new()
        {

            var context = pContext ?? new Params();

            var data = new PlanData()
            {
                workitems = context.workitems,
                context = context,
                created = Cramos.RealNow(),
                updated = Cramos.RealNow(),
                server = pContext.server,
                progress = 0,
                size = context.workitems.Length,
                state = (int)Plan.STATE.DISABLED,
                label = pLabel ?? pContext.label,
                master = pContext.masterid,
                tag = typeof(T).Name,
                result = new Conclusion()
            };

            if (context.workitems.Length == 0)
            {
                Log.error("PLAN", "Cannot start plan (" + typeof(T).Name + ") as workitems are empty");
                return null;
            }

            if (Cramos.get().db.upsert<PlanData>(data) == false)
                return null;

            var plan = (T)Activator.CreateInstance(typeof(T), new object[] { });

            plan.setContext(data.id, data);
            plan.created();

            return plan;


            /*            var workitem = Cramos.get().db.connection.Get<PlanData>(pWI);

                        if (workitem == null || Utils.classExists<Plan>(workitem.tag) == false)
                            return null;

                        var plan = Utils.getInstance<Runner>(workitem.tag);

                        if (await plan.planSpawned(workitem) == false)
                            return null;

                        return plan;*/
        }

        /*
        async public virtual Task<bool> start(Assets pAssets, Spooler.SPEED_MODE pMode, DateTimeOffset pStart, DateTimeOffset? pStop, Spooler.MODE pSpoolMode)
        {
            return await this.runContext.kickSpooler(pAssets, pMode, pStart, pStop, pSpoolMode);
        }

        async public virtual Task analyzeRun()
        {
         
            var analyser = new PerformanceAnalyser(this.cramos);

            if (this.run == null)
                return;

            await this.db.upsert<Run>(this.run);

            var result = this.cramos.getOptions().isWorker() == false ? await analyser.analyze(this.run.id) : null; 

            var mode = this.cramos.getRunMode().ToString();

            Log.info(mode, "### MODE (" + ((Spooler.SPEED_MODE)this.run.context.spoolmode).ToString() + ") ##################################################################################################");
            var speed = Utils.TimeSpanToLiteral(this.run.finished-this.run.started);
            Log.info(mode, "Real time (" + speed + ") started at (" + this.run.started + ") stopped at (" + this.run.finished + ") with datapoints (" + this.run.datapoints + ") on (" + this.run.assets.Count() + ") assets");

            if (result != null)
                result.log();
        }
    
        async public virtual Task receiveUpdate(iUpdate pUpdate)
        {

        }

        async public virtual Task runEnded()
        {

            if (run != null && this.cramos.getExitCode()==Exit.CODES.OK)
            {

                var span = (run.finished.Value - run.started.Value);
                var duration = span.TotalDays.R();
                var speed = Utils.TimeSpanToLiteral(span);

                Log.info("RUNNER", "###### RUNNER FINISHED ##########################################################");
                Log.info("RUNNER", "Duration (" + duration + ") days\t within (" + speed + ") treating (" + run.datapoints + ") datapoints");
            }

        }
        public Run getDefaultRun(long pWI, Assets pAssets)
        {

            var method = this.GetType().GetMethod("spawn", BindingFlags.Public | BindingFlags.Static);
            if (method!=null)
                return (Run) method.Invoke(null, new object[] { pWI, pAssets});

            throw new Exception("Couldn't get defaultrun for ("+this.GetType().Name+")");
        }

        async public virtual Task datasetEnded()
        {

            await this.cramos.flush();

            this.run.progress = 1;
            this.run.finished = Cramos.RealNow();
            await this.db.upsert<Run>(this.run);
        }
        */
        public static List<PlanData> getPlanByFuzzyID(string pIDOrLabel, Type pT)
        {
            if (Utils.isNumeric(pIDOrLabel))
            {
                var tmp = Cramos.get().db.Query<PlanData>("SELECT * FROM plan where id=@id and tag=@tag", new { id = int.Parse(pIDOrLabel), tag = pT.Name });
                if (tmp != null && tmp.Count()>0)
                    return tmp;
            }

            return Cramos.get().db.Query<PlanData>("SELECT * FROM plan where label is not null and lower(label) = lower(@id) and tag=@tag", new { id = pIDOrLabel, tag = pT.Name });
        }

    }

  
}
