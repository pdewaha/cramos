using CryptoExchange.Net.Authentication;
using Dapper;
using Dapper.Contrib.Extensions;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

using System.Runtime.InteropServices;
using System.Reflection;

// https://github.com/JKorf/FTX.Net

namespace Cramos
{
    abstract public class Cramos : IReceivable
    {
        public static Cramos _instance;

        public enum MODE
        {
            RELAY, RUNNER, CONSOLE, PLANNER, NOTEBOOKS
        };

        public enum ENV
        {
            ALL, TEST, LAB, PROD
        };
 

        //        private Queue queue;
        private FlowCoherence filter;
        private long runId;
        protected string name;
        protected Options options;
        private bool timersEnabled;
        public bool profile;
        protected long idCounter;
        protected int idSegment;
        protected MODE mode;
        protected Assets assets;
        private DateTimeOffset startTime;
        public DB db => this.mod<DBMS>().db;
        public DB prod => this.mod<DBMS>().prod;
        public DB lab => this.mod<DBMS>().lab;
        public DB test => this.mod<DBMS>().test;
        private Random random;
        protected bool mute;
        public clock clock;
        private Timeline timeline;
        private SimExchange simExchange;

        protected Action<iUpdate> updateSubscriber;

        protected Dictionary<Type, Module> modules;
        protected Dictionary<string, System.Timers.Timer> timers;
        protected AssetPolicy assetPolicy;
        protected Plan runner;
        protected Exit.CODES? exitCode;
        protected SemaphoreSlim semaphore;
        protected ManualResetEvent mainResetEvent;
        protected DB idGetterDB;

        public Config config => this.mod<Config>();
        private string account;
        public string machine => System.Environment.MachineName;
        public ENV? environment;

        public Cramos(MODE pMode, Options pOptions)
        {

            //MessagePackSerializer.DefaultOptions = MessagePack.Resolvers.ContractlessStandardResolver.Options.WithCompression(MessagePackCompression.Lz4BlockArray);


            

            _instance = this;

     
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

            //this.queue = new Queue(this.receiveUpdate);
            this.options = pOptions;
            this.environment = this.evalEnvironment();
            this.filter = new FlowCoherence(this);
            this.clock = new clock();
            this.timeline = Timeline.get();
            this.simExchange = new SimExchange(this, this.timeline.enqueue);   
            this.idSegment = (int)(Cramos.RealNow() - new DateTimeOffset(2022, 06, 10, 21, 0, 0, new TimeSpan(0))).Milliseconds;
            this.idCounter = 0;
            this.modules = new Dictionary<Type, Module>();
   
            this.startTime = Cramos.RealNow();
            this.name = pOptions.label;
            this.mute = pOptions.verbose == false;
            this.mode = pMode;
            this.profile = this.isTest();
            this.semaphore = new SemaphoreSlim(1);
            this.random = new Random((int) (Cramos.RealNow().ToUnixTimeSeconds() % int.MaxValue));

            if (this.options.runid.HasValue)
                this.runId = this.options.runid.Value;
            else
                this.runId = (Cramos.RealNow().Millisecond * 10000) + Process.GetCurrentProcess().Id;// Cramos.getID();

            //            SqlMapper.AddTypeHandler(typeof(string[]), new GenericArrayHandler());
            SqlMapper.AddTypeHandler(typeof(Params), new ContextTypeHandler<Params>());
            //SqlMapper.AddTypeHandler(typeof(ModelPackage), new ContextTypeHandler<ModelPackage>());
            SqlMapper.AddTypeHandler(typeof(Conclusion), new ContextTypeHandler<Conclusion>());
            SqlMapper.AddTypeHandler(typeof(Counters), new ContextTypeHandler<Counters>());

            //   Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;


            this.assetPolicy = this.options.getAssetPolicy();
            this.assets = new Assets(this.assetPolicy);

         /*   using (crono.start("AddModules"))
            {*/
                this.addModule(new Konsole(this));
                this.addModule(new Config(this));
                this.addModule(new Processes(this));
                this.addModule(new DBMS(this));
                this.addModule(new Logger(this));
                this.addModule(new Cron(this));
                this.addModule(new Counter(this));
                this.addModule(new FileHistorizer(this));
                this.addModule(new Storage(this));

                // this.addModule(new Bus(this));

                this.addModule(new Network(this));
                this.addModule(new Exchanges(this));
                this.addModule(new Accounting(this));
                this.addModule(new Broker(this));
                this.addModule(new Spooler(this));
                //this.addModule(new Historizer(this));
                this.addModule(new Sources(this));
                this.addModule(new Cluster(this));               
                //     this.addModule(new ETL(this));
                this.addModule(new Interactive(this, x => Log.info("", x)));
                this.addModule(new Relay(this));
                this.addModule(new AssetLoader(this));
         //   }
            this.timers = new Dictionary<string, System.Timers.Timer>();

            /*
            Log.console($"Process: {(Environment.Is64BitProcess ? "x64" : "x86")}, OS: {(Environment.Is64BitOperatingSystem ? "x64" : "x86")}");

            var dir = AppContext.BaseDirectory;
            Log.console($"BaseDir: {dir}");

            var direct = Path.Combine(dir, "databento_native.dll");
            Log.console($"Direct native path exists: {File.Exists(direct)}  ({direct})");

            // also check typical NuGet runtime layout in case it isn't copied
            var runtimes = Path.Combine(dir, "runtimes", "win-x64", "native", "databento_native.dll");
            Log.console($"RID native path exists: {File.Exists(runtimes)}  ({runtimes})");

            // quick directory scan
            var any = Directory.EnumerateFiles(dir, "*databento*.*", SearchOption.AllDirectories)
                               .Take(20).ToArray();
            Log.console("Found databento-related files:");

            foreach (var f in any)Log.console("  " + f);


            // 1. Get the directory where your EXE is running
            string assemblyDir = AppContext.BaseDirectory;

            // 2. Add this directory to the DLL search path for the current process
            // This tells Windows: "Look here for libcrypto-3-x64.dll and others"
            NativeLibrary.SetDllImportResolver(typeof(Databento.Client.Historical.HistoricalClient).Assembly, (libraryName, assembly, searchPath) =>
            {
                if (libraryName == "databento_native")
                {
                    // Force load the main DLL from the local path
                    return NativeLibrary.Load(Path.Combine(assemblyDir, "databento_native.dll"));
                }
                return IntPtr.Zero;
            });*/


            // Safety Check.

            Settings.PREALLOCATED_MICROMETRICS = Enum.GetNames(typeof(MicroMetric.ID)).Length;
            Settings.EXU_TYPES_COUNT = Enum.GetNames(typeof(EXU.TYPE)).Length;
        }

        public int getVersion()
        {
            return Settings.VERSION;
        }

        public ENV evalEnvironment()
        {
            if (this.getOptions().env.HasValue)
                return this.getOptions().env.Value;

            var env = Environment.GetEnvironmentVariable("CRAMOS_ENV");

            if (env == null || Enum.GetValues<ENV>().Where(x => x.ToString().ToLower() == env.ToLower().Trim()).Count() == 0)
                throw new Exception("No environnement found");

            return Enum.Parse<ENV>(env.ToLower().Trim(), true);
        }

        public List<Module> getModules()
        {
            return this.modules.Values.ToList();
        }

        public string getAccount()
        {
            return this.account ?? Settings.DEFAULT_ACCOUNT_KEY;
        }

        public void setAccount(string pAccount)
        {
            this.account = pAccount;
        }


        private void addModule(Module pModule)
        {
            this.modules.Add(pModule.GetType(), pModule);
        }

        public static bool isVisualStudio()
        {
            return System.Diagnostics.Debugger.IsAttached;
        }

        public void wait()
        {
            this.mainResetEvent = new ManualResetEvent(false);
            this.mainResetEvent.WaitOne();
        }
 
        public int getRandom()
        {
            return this.random.Next();
        }
       

        public Exit.CODES getExitCode()
        {
            return this.exitCode.Value;
        }

        public string getMachine()
        {
            return  this.machine;
        }

        public string getLabel()
        {
            return this.name;
        }

        public DateTimeOffset getStarttime()
        {
            return this.startTime;
        }

        async public virtual Task<bool> start()
        {
        //    using(var c = crono.start("KonsoleStart"))
                await this.mod<Konsole>().start();

          ///  using (var c = crono.start("LoggerStart"))
                await this.mod<Logger>().start();

          //  using (var c = crono.start("Storage"))
                await this.mod<Storage>().start();

//            using (var c = crono.start("ClusterStart"))
                await this.mod<Cluster>().start();

            //await this.mod<Bus>().start();

            //await this.mod<Historizer>().start();

            //using (var c = crono.start("NetworkStart"))
                await this.mod<Network>().start();

            this.enableTimers();

            Log.info("CRAMOS", "Starting in environment (" + this.getOptions().getEnv().ToString() + ")");

            return true;
        }

        public bool isTest()
        {
            return this.environment.Equals(ENV.TEST);
        }

        public bool isProd()
        {
            return this.environment.Equals(ENV.PROD);
        }

        public bool isLab()
        {
            return this.environment.Equals(ENV.LAB);
        }

     
        public Options getOptions()
        {
            return this.options;

        }

        public long getProcessID()
        {
            return Process.GetCurrentProcess().Id;
        }


        public long getRunID()
        {
            return this.runId;
        }

        public abstract string getDescription();

        async virtual public Task<bool> init()
        {

            if (this.mod<Storage>().getBinary() == null || File.Exists(this.mod<Storage>().getBinary()) == false)
                this.exit(Exit.CODES.NO_BINARY, "Binary path of cramos expected for parallelisation");


            foreach (var item in this.modules.Values)
            {
                if (await item.init() == false)
                {
                    Log.warning("BOOT", "Couldn't init module (" + item.GetType().Name + ")");
                    return false;
                }
            }
            /*
            foreach (var item in this.exchanges.Values)
                if (await item.init() == false)
                    return false;

            */
            this.addTimer("logger", 1000, async () => { await loggerCallback(); });

            return true;
        }

        async private Task loggerCallback()
        {

            Counters.get().Memory =  Utils.getMemoryUsed(true);

            if (mute == false)
            {
                await this.mod<Counter>().log();                
            }


            /*       if (Settings.PROFILE_MEMORY_USAGE && this.assets != null && this.assets.Count() > 0)
                       foreach (var asset in this.assets.getList())
                           asset.history.reportSize();*/
        }

        public void disableTimers()
        {
            foreach (var item in timers)
                item.Value.Stop();
        }
        public void enableTimers()
        {
            foreach (var item in timers)
                item.Value.Start();

            this.timersEnabled = true;
        }

        public void removeTimer(string pLabel)
        {
            if (this.timers.ContainsKey(pLabel))
            {
                this.timers[pLabel].Stop();
                this.timers.Remove(pLabel);
            }
        }

        public System.Timers.Timer addTimer(string pName, long pInterval, Func<Task> pCB, bool pEnabled=true)
        {
            var timer = new System.Timers.Timer();
            timer.Elapsed += async (a, b) => { await pCB(); };
            timer.Interval = pInterval;
            timer.Enabled = timersEnabled && pEnabled;
            this.timers[pName] = timer;

            return timer;
        }

        public MODE getRunMode()
        {
            return this.mode;
        }
        /*
        public DateTimeOffset? evalSyncTime( bool pExpectCoherentSyncTime=true)
        {         
            var time = this.db.getLowestPossibleSyncTime(this.assets);

            if (time.HasValue == false)
            {
                Log.warning(this.GetType().Name, "Couldn't determine start time, IMPORTER/boiler run needed?");

                if (pExpectCoherentSyncTime)
                    this.exit(Exit.CODES.INCOMPLETE_ASSETS);

                return null;
            }

            Log.info(this.GetType().Name, "Starting "+ this.GetType().Name + " at (" + time.Value + ")");

            return time.Value;
        }
        */

        async virtual public Task close()
        {

            crono.dump();

            foreach (var item in modules.Values)
                await item.close();
            /*
            foreach (var item in exchanges.Values)
                await item.close();*/
        }

        public bool isExiting => this.exitCode.HasValue;

        public virtual void exit(Exit.CODES pExitCode, string pOptionalMessage = null, Action pCB = null, bool pBlock=false)
        {
            Log.console("Exit invoked with code (" + pExitCode + "), with message ("+(pOptionalMessage ?? "EMPTY")+")");

            var thread = new Thread( async () =>
            {
                if (this.exitCode.HasValue)
                {
                    Log.error("CRAMOS", "Double exit invoked!! May lead to inconsitencies");
                    return;
                }

                this.exitCode = pExitCode;

                if (this.exitCode != Exit.CODES.OK)
                    Log.warning("CRAMOS", "Exit request with code (" + pExitCode.ToString() + ") with message (" + (pOptionalMessage ?? "NONE") + ")");
                else
                {
                    if (pOptionalMessage != null)
                        Log.info("CRAMOS", pOptionalMessage);
                }

                //  this.mod<Spooler>().unsubscribe();
                this.mod<Network>().setEnabled(false);

                this.disableTimers();

                if (pExitCode == Exit.CODES.OK)
                {
                  //  Bus.get().waitTillEmpty();
                    // this.mod<Historizer>().waitTillEmpty().GetAwaiter().GetResult();
                }


                this.close().GetAwaiter().GetResult();

                if (this.db!=null)
                    this.db.close();

                if (pCB != null)
                    pCB();

                Log.info("CRAMOS", "Finished with exceptions (" + Log.getExceptionsCount() + ")");

                Log.info("CRAMOS", "Exit finished on (" + Cramos.RealNow().R() + ") cleanup. exiting with code (" + ((int)pExitCode) + ")");

                Environment.Exit((int)pExitCode);
            });

            thread.Start();

            if (pBlock)
                    thread.Join();
        }

        async public Task flush()
        {

            Log.info("CRAMOS", "Flushing queues");

            foreach (var module in this.modules.Values)
                module.flush();

            await Task.Delay(500);

            foreach (var module in this.modules.Values)
                module.flush();

            Log.info("CRAMOS", "Queue flushing finished");
        }


        public bool inMode(MODE pMode)
        {
            return this.mode.Equals(pMode);
        }

        public void setAssets(Assets pAssets)
        {
            this.assets = pAssets;
        }

        public Assets getAssets()
        {
            return this.assets;
        }

        public Asset getAsset(string pSymbol)
        {
            return this.assets.get(pSymbol);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Asset getAsset(long pID)
        {
            return this.assets.get(pID);
        }

        public bool isMute()
        {
            return this.mute;
        }

        public T mod<T>() where T : Module
        {
            return this.modules.ContainsKey(typeof(T)) ? this.modules[typeof(T)] as T : null;
        }

        /*
        public virtual void broadcast(Update pUpdate)
        {
            this.mod<Network>().broadcast(pUpdate);
            Bus.notify(pUpdate);
        }

/*
public virtual void progressTick(string pSymbol = ".")
{
    Konsole.tick(pSymbol);
}*/

        public long generateID()
        {
            try
            {
                this.semaphore.Wait();

                if (this.idGetterDB == null)
                {
                    this.mod<DBMS>().requestPrivateDBAccessor(this);
                    this.idGetterDB = this.mod<DBMS>().getFor(this.GetType());
                }

                return this.idGetterDB.getID();

                /*var id = ((long)this.idSegment) << 21;
                id += (long)idCounter++;

                return (long)id;*/
            } finally
            {
                this.semaphore.Release();
            }
        }

        abstract public NodeUpdate getActivityDescription();

        public virtual bool receiveUpdate(iUpdate pUpdate)
        {

            using (crono.start("ReceiveUpdate"))
            {
                try
                {

                    Counters.get().MessageIn++;
                    //this.mod<Counter>().Input("Messages");

                    if (this.filter.isEligible(pUpdate) == false)
                    {
                        Log.info("CRAMOS", "Received uneligible update with id (" + pUpdate.id + ") and type (" + pUpdate.GetType().Name + ")");
                        return false;
                    }

                    if (pUpdate is RunUpdate)
                    {
                        var update = pUpdate as RunUpdate;

                        if (update.isFromNetwork && this.mode != MODE.RUNNER)
                        {
                            if (update.isFinished())
                                Konsole.info("Run (" + update.run.runtype + ":" + update.run.id + ") ended with exitcode (" + ((Exit.CODES)update.run.exitcode).ToString() + ") on workitems (" + update.run.workitems.limit(10) + ")", Konsole.TYPE.CLUSTER);

                            if (update.getState() == RunUpdate.STATE.STARTED)
                                Konsole.info("Run (" + update.run.runtype + ":" + update.run.id + ") started on workitems (" + update.run.workitems.limit(10) + ")", Konsole.TYPE.CLUSTER);
                        }
                    }

                    if (pUpdate is BroadcastUpdate)
                    {
                        var update = pUpdate as BroadcastUpdate;
                        //if (update.isLocal() == false)
                            Konsole.info(update.message, Konsole.TYPE.CLUSTER, ConsoleColor.DarkYellow);
                    }
                    /*
                    if (pUpdate is AssetUpdate && pUpdate.source != this.getRunID())
                    {
                        var update = pUpdate as AssetUpdate;

                        Log.info("CRAMOS", "Received asset updated for (" + update.asset + ")");

                        var asset = this.mod<Storage>().loadAsset(update.asset);
                        if (asset != null)
                            this.assets.add(asset);
                    }
                    */
                    crono c = null;

                    foreach (var module in this.modules.Values)
                    {
                        if (module.isActive() == false)
                            continue;

                        /*     using (crono.start("Rcv" + module.GetType().Name))
                             {                            */
                        
                        module.receiveUpdate(pUpdate);
                        //}
                    }

                    if (this.updateSubscriber != null)
                        this.updateSubscriber(pUpdate);

                }
                catch (Exception e)
                {
                    Log.error("UPDATE", "Exception during update reception (" + e.Message + ")", e);
                }

            }
            return true;
        }


        public SimExchange getSimExchange()
        {
            return this.simExchange;
        }
        public Timeline getTimeline()
        {
            return this.timeline;
       }

        public clock getClock()
        {
            return this.clock;
        }

        public void setMute(bool pEnabled)
        {
            this.mute = pEnabled;

            if (this.mute)
                this.mod<Logger>().setLogLevel(Microsoft.Extensions.Logging.LogLevel.Information); 
            else
                this.mod<Logger>().setLogLevel(Microsoft.Extensions.Logging.LogLevel.Debug);
        }


        public virtual void manualMarketRefresh()
        {
            Log.debug("INTERACTIVE", "Not supported in this mode");
        }

        public void setAutomatedMarketRefresh(bool pEnabled)
        {

        }

        public void subscripbeToUpdates(Action<iUpdate> pCB, bool pEnabled)
        {
            this.updateSubscriber = pEnabled ? pCB : null;
        }

     

        public static DateTimeOffset RealNow()
        {
            if (_instance != null)
                return _instance.getClock().getRealTime();

            return Cramos.RealNow();
        }

        public static DateTimeOffset Now()
        {
            if (_instance != null)
                return _instance.getClock().getVirtualClock();

            return Cramos.RealNow();
        }

        public static long getID()
        {
            return _instance.generateID();
        }

        public static Cramos get()
        {
            return _instance;
        }

        public TimeSpan getUptime()
        {
            return Cramos.RealNow() - this.startTime;
        }
        async public Task<bool> executeCommandLine(string pCommand)
        {
            if (await this.mod<Interactive>().prepareCommand(pCommand, false) == false)
                this.exit(Exit.CODES.COMMANDLINE_PARSE_ERROR, "Unable to execute command (" + pCommand + ")");
            else
                this.exit(Exit.CODES.OK, "Successfully executed command");

            return true;
        }

    }
}
