using CryptoExchange.Net.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Pipeline : co, IReceivable
    {
    
        public long id;
        private List<Asset> assets;
        public Params parameters => this.current.parameters;

        private long datapoints;
        public long totalDataPoints;

        private System.Timers.Timer timer;

        private Speed stageSpeed;
        private Speed experimentSpeed;
        
        public bool breakIterations;
        private bool breakFabric;

        private SemaphoreSlim mutex;
        private Job current;

        public double progress;
        // -------------------------------------------------------------
        public Pipeline()
        {
         
        }

        //---------------------------------------------------------------


        private bool process(Job pJob)
        {

            this.labeling.start(this.current);
            // this.ml.start(this.current);

            return true;
        }



        async public Task<bool> start(long pID, List<Asset> pAssets, Params pParameters)
        {
            this.id = pID;
            this.stageSpeed = new Speed(3);
            this.experimentSpeed = new Speed(3);
 
            this.assets = pAssets;
            this.breakFabric = false;

            pParameters.stop = Utils.roundToDay(this.parameters.stop ?? Cramos.RealNow());
            this.timer = this.cramos.addTimer("FabricProgress", 60000, logProgress);

            this.mutex = new SemaphoreSlim(1);

            this.cramos.clock.enable();

            var bus = new SimBus(this.cramos);
            Bus.setBus(bus);
            bus.start();


            /*
  if (await this.mod<Exchanges>().start() == false)
      return false;

  if (await this.mod<Accounting>().start() == false)
      throw new Fail("Accounting fail");

  if (await this.mod<Broker>().start() == false)
      throw new Fail("Broker start fail");
  */
            var quotes = this.assets.Select(x=>x.quote).Distinct().ToArray();

            if (quotes.Count()>1)
                throw new Fail("Having multiple quotes ("+quotes.limit()+") which is not supported");
            /*
            if (this.mod<Accounting>().setBudget(quotes.First(), (decimal)this.parameters.budget) == false)
                throw new Fail("Accounting fail");
   */
            
            this.current = new Job() { fabricid = pID, parameters = this.parameters, counters = Counters.get() };

            try
            {
                if (this.featuresBuilder.start(this.current) == false)
                {
                    Log.error("PIPELINE", "Couldn't build features");
                    return false;
                }

                var unfolder = new Unfolder(this.parameters, this.labeling.getDimensions(this.current));
                var workset = unfolder.unfold();

                Log.info("PIPELINE", "Unfolded job (" + pID + ") to (" + workset.Count() + ") elements");

                for (var i = 0; i < workset.Count(); i++)
                {
                    this.setProgress((double)i / (double)workset.Count());

                    this.process(this.current);
                }
            }
            catch (Exception e)
            {
                Log.error("FABRIC", "Error in fabric (" + e.Message + ")", e);
                return false;
            }
            finally
            {
                this.timer.Stop();
                await this.logProgress();
            }

//            this.logConclusions(workSet);

            return true;
        }

        async public Task<string> getProgressDescription() => "Fabric for run (" + this.id + ") at (" + this.progress.R() + ")";

        private void logConclusions(Job[] pWorkSet)
        {
            Log.console("Pipeline finished with ("+ pWorkSet.Count() + ") in workset of whom (" + pWorkSet.Where(x => x.killed).Count() + ") were killed");

        //    Log.console(JsonConvert.SerializeObject(pWorkSet)); 

            var validJobs = pWorkSet.Where(x => x.killed==false && x.report != null).ToList();

            if (validJobs.Count() == 0)
            {
                Log.trace("CONCLUSION", "No conclusion as no job succeeded");
                return;
            }

            foreach (var job in validJobs)
            {
//                this.cramos.db.upsert<Experiment>(Experiment.from(job));

                if (job.report != null)
                    this.cramos.db.upsert<SynthesisReport>(job.report);
            }

            ExperimentHelper.logListing(validJobs.Select(x => x.id).ToArray());

            Log.info("PIPELINE", "Mapping of experiments to runners: "+pWorkSet.Select(x=>x.id+"=>"+(x.runid.ToString() ?? "<NULL>")).limit(pWorkSet.Count()));
        }
        /*
        async private Task<Job[]> exploreStage(Stage pStage, Params pParameters, Job[] pStartSet)
        {

            var iterations = 0;
            this.explorer = new Explorer(this);
            List<Job> newJobs = new List<Job>();

            pStage.iterations = pStartSet.Count();

            try
            {
                using (var c = crono.start(stage.ToString()))
                {

                    if (pStage.isAllowed(pParameters) == false)
                    {
                        pStage.invocations++;
                        return pStartSet;
                    }

                    this.current = pStage;
                    this.current.isWorking = true;

                    for (var i = 0; i < pStartSet.Length; i++)
                    {
                        var job = pStartSet[i];

                       // ModelRegistry.get().reset();
                        this.explorer.Init(job, pStage.getStageEnum());
                        newJobs.AddRange(this.explorer.unfold());

                        //var subStageSize = this.explorer.Count();
                        // Log.info("FABRIC", "Stage (" + pStageEnum + ") at workitem (" + (i + 1) + "/" + pStartSet.Count() + ") with expanded size (" + this.explorer.Count() + ")");

                        this.stageSpeed.Start();
                        this.totalDataPoints = 0;

                        pStage.iterations += this.explorer.Count()-1;

                        while (this.explorer.isFinished == false)
                        {
                            try
                            {
                                job = this.explorer.getJob();

                                crono.remove("StageExecutionTime");
                                using (var sc = crono.start("StageExecutionTime"))
                                {
                                 

                                    //cramos.mod<Counter>().Count("STAGE_" + stage.GetType().Name);

                                    iterations++;

                                    this.reset();
                                    pStage.reset();

                                    this.experimentSpeed.Start();

                                    pStage.start(job);
                                     
                                    var runtime = (int) sc.getRuntime().TotalSeconds;

                                    Log.trace("FABRIC", "Stage (" + pStage.getStageEnum() + ") on workitem (" + (i + 1) + "/" + pStartSet.Count() + ")  sub iterations (" + iterations + "/" + pStage.iterations + ") with parameters (" + this.explorer.describe(job, pStage.getStageEnum()).Describe() + ") took (" + runtime + "s)");

                                    pStage.invocations++;

                                    job.runtime += runtime;
                                }

                            }
                           /* catch (Exception e)
                            {
                                //Log.error("FABRIC", "Error in fabric stage (" + pStage.getStageEnum() + ") (" + e.Message + ")");

                                throw (e);
                            }*//*
                            finally
                            {
                                totalDataPoints += datapoints;
                            }                         
                        }
                    }

                    await pStage.waitUntilDone();

                    var topPicks = (pStage.lamp != null) ? pStage.lamp.getBest( ((int?)pParameters.count) ?? Settings.SIMULATION_TOP_PICKS).ToArray() : newJobs.ToArray();
                     
                    if (await pStage.wrapup(topPicks) == false)
                    {
                        Log.error("PIPELINE", "Couldn't wrap up stage (" + pStage.GetType().Name + ")");
                    }


                    Log.info("FABRIC", "Finished stage (" + pStage.getStageEnum() + "), having (" + topPicks.Count() + ") picks, finished after (" + iterations + ") iterations within (" + c.getPrettyRuntime() + ") with speed (" + this.stageSpeed.getSpeed(this.totalDataPoints)?.throughput.R(0) + " dp/s)");

                    return topPicks;
                }
            }
            finally
            {
                if (this.current != null)
                    this.current.isWorking = false;
            }

        }
    

        public string Describe(Job pJob, STAGE? pStage)
        {
            return this.explorer.describe(pJob, pStage).Describe();
        }

        public double progress => this.stages.Average(x => (double)x.Value.getInvocations() / Math.Max(1, (double)x.Value.iterations));
          */

        async protected virtual Task logProgress()
        {

            Log.info("PIPELINE", await this.getProgressDescription());
                 
//       Log.info("FABRIC", "Progress (" + progress.Percent() + ") with speed (" + this.experimentSpeed.getSpeed(this.datapoints)?.throughput.R(0) + " dp/s), with counters (" + counters + ")");

        } 
 

     

        public void stopOperations()
        {
            Log.info("FABRIC", "Iterations stop invocation");
            this.breakIterations = true;
        }
         

        public void setProgress(double pProgress)
        {
             this.progress = pProgress;
        } 
        
        public bool receiveUpdate(iUpdate pUpdate)
        {
            this.featuresBuilder.receiveUpdate(pUpdate);
            
            return true;
        }
        
    }
}
