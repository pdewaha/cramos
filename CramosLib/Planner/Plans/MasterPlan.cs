using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using Tensorflow.Contrib.Train;


namespace Cramos
{
    abstract public class MasterPlan<T> : Plan where T: MasterPlan<T>.Pad, new()// formerly SIM
    {

        public enum COMMAND
        {
            CONTINUE, KILL
        };

        public const int LAMPLIGHT_THROTTLE_IN_S = 60;
        public const int DEFAULT_HITSIZE = 10;
        public const double MIN_DELTA_IN_PROGRESS = 0.01d;

        public class Pad
        {
            public long? runid;
            //public PerformanceReport report;
            public double progress;
            public Params parms;
            public long id;
            public DateTimeOffset? started;
            public DateTimeOffset? finished;
            public long datapoints;
            public double? lastProgress;
            public long runtime;
            public bool killed;
        };

        private bool isWorking;
        protected int activeWorkers;
        private Dictionary<long, T> pads;
        private long iterations;
        protected long datapoints;
        private SemaphoreSlim mutex;
        private SemaphoreSlim semaphore;

        private List<T> finished;

        public MasterPlan() : base()
        {
        }

        public override Run spawnRun()
        {
            return base.spawnRun();
        }

        async public override Task<bool> executeRun(Run pRun)
        {
            base.executeRun(pRun);


            var workerCount = (int)pRun.context.workers;

            // workerCount = 8;
            //pRun.context.logging = true;

            this.pads = new Dictionary<long, T>();
            this.semaphore = new SemaphoreSlim(Math.Max(1, workerCount));
            this.mutex = new SemaphoreSlim(1);
            this.activeWorkers = 0;
            this.iterations = 0;
            this.finished = new List<T>();  
            
            return true;
        }



        protected abstract long spaceSize { get; }
        protected abstract Plan createPlan(T pPad);
        protected abstract COMMAND analyze(T pPad);
        protected abstract void finalize(T pPad);


        public T start(Params pParms)
        {
            try
            {
                Log.info("MASTER", "Starting new sub-processes");

                this.semaphore.Wait();

                pParms.masterid = this.data.id;

                var pad = this.spawn(pParms);

                pad.parms.logfile = null;
                
                if (this.createPlan(pad).start())
                {
                    this.activeWorkers++;
                    this.iterations++;
                }

                return pad;
            }
            catch (Exception e)
            {
                Log.error("MASTER", "Error during simulation (" + e.Message + ")");
            }
            finally
            {
                this.isWorking = false;
            }

            return null;
        }

        protected List<T> getAllPads() => this.finished;

        private void wrapup(T pPad)
        {
            try
            {
                this.mutex.Wait();

                Log.debug("MASTER", "Experiment (" + pPad.id + ") wrapped up");

                pPad.runtime = (long)((pPad.finished ?? Cramos.RealNow()) - pPad.started.Value).TotalSeconds;

                this.finished.Add(pPad);    
                Log.info("MASTER", "Wrapped up worker, total workers active now (" + this.activeWorkers + ")");
            }
            catch (Exception e)
            {
                Log.error("MASTER", "Error during wrapup of slave (" + pPad.runid + ")", e);
            }
            finally
            {
                this.activeWorkers--;
                this.mutex.Release();
                this.semaphore.Release();
                this.finalize(pPad);
            }            
        }


        public override bool receiveUpdate(iUpdate pUpdate)
        {
            base.receiveUpdate(pUpdate);

            if (pUpdate is RunUpdate)
            {
                var update = pUpdate as RunUpdate;

                if (update.getMagicCookie().HasValue && this.pads.ContainsKey(update.getMagicCookie().Value))
                {
                    var pad = this.pads[update.getMagicCookie().Value];

                    //Log.debug("SIM", "Received update on sim run  ("+update.run.id+") in state ("+update.getState()+") with progress ("+update.getProgress().R(2)+")");

                    var additionalDataPoints = update.getDatapoints() - pad.datapoints;

                    pad.progress = update.getProgress();
                    pad.datapoints = update.getDatapoints();
                    pad.runid = update.run.id;
                    
                    this.datapoints += additionalDataPoints;
                      
                    if (update.isFinished())
                    {
                        pad.finished = Cramos.RealNow();
                        this.wrapup(pad);
                    }

                    var progress = (double)(this.iterations - this.activeWorkers) / (double)this.spaceSize;

                    // Log.console("SETTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTT " + progress);

                    this.setRunProgress(progress, additionalDataPoints);

                    if (update.getState() == RunUpdate.STATE.STARTED)
                    {
                        pad.started = Cramos.RealNow();
                    }

                    if (update.getState() == RunUpdate.STATE.UPDATE)
                    {
                        // TODO
                        //*this.setRunProgress(this.datapoints);
                        //this.pipeline.setProgress(this.jobs.Values.Average(x => x.progress), this.jobs.Values.Sum(x => x.datapoints));

                        if (pad.lastProgress.HasValue == false || ((pad.progress - pad.lastProgress) >= MIN_DELTA_IN_PROGRESS))
                        {
                            pad.lastProgress = pad.progress;
                            if (this.analyze(pad) == COMMAND.KILL)
                            {
                                this.mod<Cluster>().request(NodeUpdate.TYPE.KILL, pad.runid.ToString());
                                pad.killed = true;
                                Counters.get().SimLampLightKills++;
                                pad.finished = null;
                            }
                        }
                    }
                }
            }

            return true;
        }

        /*

        public void analyze(Pad pPad)
        {

            Log.info("SIM", "Running SimLamplight on (" + pPad.job.id + ") with runner (" + pPad.runid.Value + ")");

            if (pPad.runid.HasValue)
                pPad.job.report = SynthesisReport.Aggregate(pPad.runid.Value);
            else
                pPad.job.report = new SynthesisReport() { id = pPad.job.id, created = Cramos.RealNow() };

            var result = this.lamp.evaluate(pPad.job, pPad.progress);

            Log.file("lamplight", "Runner (" + pPad.runid + ") is at progress (" + pPad.progress.Percent() + ") with verdict (" + result.opinion + ") with fitness (" + result.fitness + ")");

            if (pPad.progress < 1 && result.opinion == LampLight.OPINION.BREAK && pPad.runid.HasValue)
            {

                if (pPad.parms.optimize == false || pPad.progress <= pPad.parms.minprogress)
                {
                    Log.file("lamplight", "Not (yet?) allowed to break current sim experiment (" + pPad.job.id + ") with runner (" + pPad.runid + ") with low fitness (" + result.fitness + ")");
                    return;
                }

                Log.file("lamplight", "Breaking current sim experiment (" + pPad.job.id + ") with runner (" + pPad.runid + ") with low fitness (" + result.fitness + ")");

                //this.pipeline.stopOperations();

            }
        }
        */

        async public Task<bool> waitUntilDone()
        {
            Log.info("Master", "All workers spawned, waiting for completion");

            while (this.activeWorkers > 0)
            {
                Log.debug(this.GetType().Name, this.GetType().Name+" waiting for (" + this.activeWorkers + ") workers to finish");
                await Task.Delay(2000);
            }

            return true;
        }
         
       
        private T spawn(Params pParms)
        {
            try
            {
                this.mutex.Wait();

                var pad = new T()
                {
                    id = Cramos.getID(),
                    progress = 0,
                    runid = null,
                    parms = null,
                    started = Cramos.RealNow(),
                    finished = null
                };

                pad.parms = pParms.cloneAndMerge(new Params()
                {
                    magicCookie = pad.id
                });

                this.pads.Add(pad.id, pad);

                return pad;

            }
            finally
            {
                this.mutex.Release();
            }

            return null;
        }
          
    }
}
