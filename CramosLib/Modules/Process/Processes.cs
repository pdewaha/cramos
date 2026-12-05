using DapperExtensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.ML.AutoML.CodeGen;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class Processes : Module
    {
        protected class job {
            public job(Run pRun)
            {
                run = pRun;
                outputs = new RingBuffer<string>(199);
            }

            public Run run;
            public Process process;
            public RingBuffer<string> outputs;
            public StreamWriter logfile;
            public string logfilelocation;
        };

        protected Dictionary<long, job> jobs;
        protected List<string> arguments;
        protected int workers;
        protected bool enabled;
        protected BlockingCollection<Run> queue;
        protected SemaphoreSlim semaphore;

        public Processes(Cramos pCramos) : base(pCramos)
        {
            this.queue = new BlockingCollection<Run>();
            this.jobs = new Dictionary<long, job>();
            this.semaphore = new SemaphoreSlim(1);
        }

        async public override Task<bool> init()
        {
            this.arguments = this.cramos.getOptions().getArguments();
            this.workers = Settings.PARALLEL_PROCESS_LIMIT;

            return true;
        }

        public int getQueueSize()
        {
            return this.queue.Count();
        }

        public override Task close()
        {            
            this.killAll();

            return base.close();
        }

        public bool killAll()
        {
            Log.info("PROCESSES", "Killing all workers ("+ this.jobs.Values.Count()+ ")");


            foreach (var job in this.jobs.Values)
            {
                if (job.process != null) 
                    job.process.Kill();
            }

            int i = 0;
            do
            {
                Task.Delay(100).Wait();
                i++;
            } while (this.workers > 0 && i < 10);


            return true;
        }

        public bool kill(string pRunID)
        {            
            var job = this.jobs.Values.Where(x => x.run.context.label != null && x.run.context.label.onlyAlphaNumeric() == pRunID.onlyAlphaNumeric()).FirstOrDefault();

            if (pRunID.isNumeric() && this.jobs.ContainsKey(long.Parse(pRunID)))
            {
                if (this.jobs.TryGetValue(long.Parse(pRunID), out job) == false)
                    job = null;
            }

            if (job != null)  
            {
                Log.info("PROCESSES", "Killing locally managed runid ("+pRunID+")");

                job.process.Kill();
                return true;
            }

            return true;
        }
 
        public bool request(Run pRun, bool pForce = false)
        {
            Log.info("PROCESS", "Received run request with current queue size (#" + this.queue.Count() + ") with (" + this.workers + ") capacity");

            if (pForce)
                this.run(pRun);
            else
                this.queue.Add(pRun);

            return true;
        }


        private List<string> filterArgs(List<string> pArgs, List<string> pFilter = null)
        {
            var result = new List<string>();
            var argumentFilter = new List<String>(new string[] { "--workers", "--binary", "--synchronize", "--mode", "--env" });

            if (pFilter != null)
                argumentFilter.AddRange(pFilter);

            foreach (var arg in pArgs)
            {
                var blacked = false;

                foreach (var black in argumentFilter)
                    if (arg.ToLower().StartsWith(black.ToLower()))
                        blacked = true;

                if (blacked == false)
                    result.Add(arg);
            }

            return result;
        }

        async public override Task<bool> start()
        {
            this.enabled = true;

            new Thread(async () =>
            {
                while (this.enabled)
                {

                    Run current = null;
                    try
                    {

                        Counters.get().Capacity = this.workers - this.getWorkerLoad();
                        Counters.get().WorkerLoad = this.getWorkerLoad();
                        Counters.get().QueueSize = this.getQueueSize();

                        if (this.queue.TryTake(out current, 250))
                            this.run(current);

                    }
                    catch (Exception ex)
                    {

                        Log.error("PROCESSES", "Exception during run of (" + current.id + ") with (" + ex.Message + ")", ex);
                    }
                    do
                    {
                        await this.filterFinishedProcesses();
                        await Task.Delay(150);

                    } while (this.jobs.Count >= this.workers);

                }

                while (this.jobs.Count > 0)
                {
                    await this.filterFinishedProcesses();
                    await Task.Delay(100);
                }

                this.cramos.exit(Exit.CODES.OK, "Finished parallel run");

            }).Start();

            return true;
        }

        public int getWorkerLoad()
        {
            return this.jobs.Count;
        }

        private bool run(Run pRun)
        {
            var binary = this.getBinary();
            if (binary == null)
            {
                Log.error("PROCESSES", "Couldn't get binary to execute processes");
                return false;
            }

            /*if (pRun.context.start.HasValue==false)
                pRun.context.start = Cramos.RealNow();                */

            this.db.upsert<Run>(pRun);

            var args = new List<string>(); // this.filterArgs(pRun.toArguments());

            binary = (binary.Contains(" ") ? "\"" + binary + "\"" : binary);

            if (!string.IsNullOrWhiteSpace(this.getCramos().getOptions()?.db))
                args.Add("--db=" + this.getCramos().getOptions().db);

            if (!string.IsNullOrWhiteSpace(this.getCramos().config?.getResolvedConfigPath()))
                args.Add("--config=" + this.getCramos().config.getResolvedConfigPath());

            args.Add("--binary=" + binary);
            args.Add("--folder=" + this.getCramos().getOptions().folder);
            args.Add("--runid=" + pRun.id);
            args.Add("--env=" + this.getCramos().getOptions().env);
            args.Add("--mode=" + (Cramos.MODE.RUNNER.ToString()));


            if (this.cramos.getLabel() != null && this.cramos.getLabel().Length>0)
                args.Add("--container=" + this.cramos.getLabel().onlyAlphaNumeric());

            if (pRun.context.label!=null)
                args.Add("--label=" + Utils.onlyAlphaNumeric(pRun.context.label));

            //            args.Add("--isworker=true");

            var job = new job(pRun)
            {

            };

            if (pRun.context.logging)
            {

                var defaultFilename = (pRun.context.label!=null && pRun.context.label.Length>0 ? Utils.onlyAlphaNumeric(pRun.context.label)+"-" : "").ToLower()+pRun.id+"-"+Cramos.RealNow().ToString("yyMMdd_HHmm")+".log";

                var filename = this.cramos.mod<Storage>().getLocationFor("log", pRun.context.logfile ?? defaultFilename, pRun.runtype.ToLower());
                 
                try
                {
                    if (Directory.Exists(Path.GetDirectoryName(filename)) == false)
                        Directory.CreateDirectory(Path.GetDirectoryName(filename));

                    Log.file("RUNNER", "Logging output to (" + filename + ") for run (" + pRun.id + ")");
                    job.logfile = new StreamWriter(filename, append: true);
                    job.logfile.AutoFlush = this.cramos.isTest();
                    job.logfilelocation = filename;

                } catch (Exception e)
                {
                    Log.error("RUNNER", "Couldnt handle logfile (" + filename + ")");
                    job.logfile = null;
                }

            }             

            job.process = CmdLine.startProcessWithOutput(binary, args, (x) => { this.logOutput(this.jobs.ContainsKey(pRun.id) ? this.jobs[pRun.id] : null, pRun.id+"> " + x); }, (x) => { this.logOutput(this.jobs.ContainsKey(pRun.id) ? this.jobs[pRun.id] : null, pRun.id + " Err> " + x); });

            this.jobs.Add(pRun.id, job);


            return true;
        }

        private string getBinary()
        {
            var binary = this.cramos.mod<Storage>().getBinary();

            if (Cramos.isVisualStudio())
                return binary;

            try
            {
 
                if (binary == null)
                    return null;

                if (File.Exists(this.cramos.mod<Storage>().getBinary()) == false)
                    return null;


                var ts = File.GetLastWriteTimeUtc(binary);

                var targetBinary = this.cramos.mod<Storage>().getLocationFor("tmp", ts.ToString("yyyyMMddHHmmss") + ".cramos");

                if (File.Exists(targetBinary))
                    return targetBinary;

                File.Copy(binary, targetBinary);

                Log.info("PROCESSES", "Updated execution binary (" + binary + ")");

                return targetBinary;

            } catch (Exception e)
            {
                Log.error("PROCESSES", "Exceptionduring binary copying ("+binary+") with ("+e.Message+")");
            }

            return null;
        }

        private void logOutput(job pJob, string pOutput)
        {
            if (pJob == null)
            {
                Log.warning("PROCESSES", "Message from zombie job> " + pOutput);
                return;
            }

            if (pJob.run.context.livelog)
                Konsole.info(pOutput);

            if (pJob.logfile != null)
            {
                pJob.logfile.WriteLine(pOutput);

                if (Cramos.RealNow().Ticks % 20 == 0)
                    pJob.logfile.Flush();

            }

        }


        async private Task<bool> filterFinishedProcesses()
        {
            try
            {
                this.semaphore.Wait();

                var job = this.jobs.Where(x => x.Value.process.HasExited).Select(x=>x.Value).FirstOrDefault();
                if (job == null)
                    return false;

                Plan plan = null;

                var run = this.db.loadRun(job.run.id);
                if (run != null)
                {
                    if (run.finished.HasValue == false)
                        run.finished = Cramos.RealNow();

                    run.exitcode = job.process.ExitCode;
                    run.output = String.Join("\n", job.outputs.Reverse().ToList());

                    this.db.upsert<Run>(run);
                }

                if (job.logfile != null)
                {
                    Log.info("PROCESSES", "Run finished, logfile available at (" + job.logfilelocation+")");
                    job.logfile.Close();
                    job.logfile = null;
                }

                this.jobs.Remove(job.run.id);

                Log.info("PROCCESS", "Cleaning up run (" + run.id + ")");

                Bus.notify(new RunUpdate(run.exitcode.HasValue == false || run.exitcode.Value != (int)Exit.CODES.OK ? RunUpdate.STATE.FAILED : RunUpdate.STATE.FINISHED, run));
                //Bus.notify(new RunUpdate(Cramos.RealNow(), run), true, false);

            }
            catch (Exception ex)
            {
                Log.error("PROCESSES", "Error during filtering of finished processes (" + ex.Message + ")", ex);
            }
            finally
            {
                this.semaphore.Release();
            }

            return true;
        }

        
    }
}