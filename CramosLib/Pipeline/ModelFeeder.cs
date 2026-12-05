using Cramos.Commands;
using CsvHelper;
using DapperExtensions.Mapper;
using Google.Protobuf.Reflection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;
using Tensorflow.Sessions;
using static Plotly.NET.StyleParam.LinearAxisId;
using static Plotly.NET.StyleParam.Range;

namespace Cramos
{
    public class ModelFeeder 
    {
        public const int PROGRESS_CALLBACK_FREQUENCY = 200000;
        private Feed feed;
        private IFeatureModel model;
        private Cramos cramos => Cramos.get();
        private Fabric fabric;
        private SemaphoreSlim exitGuard;

        private CompiledFeatureSet featureSet;
        private UnifiedModelDiscovery discovery;
        private ModelRegistry registry;
        private FeatureDataSet dataset;

        public ModelFeeder(Fabric pFabric) : base()
        {
            fabric = pFabric;
            this.exitGuard = new SemaphoreSlim(1);
            
        }
 
        public void spool(List<Asset> pAssets, LineUp pLiner)
        {
            this.exitGuard.Wait();

            try
            {
                int i = 1;
                while (pLiner.remaining > 0)
                {
                    var x = pLiner.get();
                    var a = this.cramos.getAsset(x.asset);
                    this.cramos.clock.setVirtualClockTo(x.clientDateTime, null, false);
                    this.feed.receiveData(a, x);
                    this.featureSet.PopulateFeatures();
                    //this.featureSet.print();
                    this.dataset.write(a, x, this.featureSet.featureVector);


                    if (i++ % PROGRESS_CALLBACK_FREQUENCY == 0)
                    {
                        if (Cramos.get().isExiting)
                        {
                            Log.error("ModelFeeder", "Cramos is exiting, yet still spooling");
                        }

                        this.fabric.feedProgress();
                    }
                }

                //this.exitGuard = new Mutex();   
                this.fabric.feedProgress();

                Log.info("ModelFeeder", "ModelFeeder, finished spooling with exitGuard count (" + this.exitGuard.CurrentCount + ")");

                
            } catch (Exception e)
            {
                Log.error("ModelFeeder", "ModelFeeder generated exception ("+e.Message+")", e);
                throw e;

            }
            finally
            {
                this.exitGuard.Release();
            }

        }
        /*
        public void receiveUpdate(iUpdate pUpdate)
        {
            if (pUpdate is SpoolProgressUpdate)
            {
                this.fabric.notifyProgress((pUpdate as SpoolProgressUpdate).progress);

                //Bus.notify(new RunUpdate(RunUpdate.STATE.UPDATE, this.run));
            }
        }
        */
        public IFeatureModel start(Fabric.Pad pPad)
        {
            
            var start = pPad.parms.start.Value.AddDays(-1);
            var stop = pPad.parms.stop.Value;
            var length = (stop - start).TotalDays;

            this.feed = Feed.Instance;

            if (length == 0 || stop > Cramos.RealNow())
                throw new Fail("Invalid timeframe");

            this.model = pPad.model;

            if (this.setupState(pPad, start, stop) == false)
                return null;

            var assets = this.feed.getAssets();

            this.cramos.setAssets(assets);

            Log.info("FEATURES", "Building Features with variables\n" + pPad.parms.dumpContext(true, false));

            if (assets.loadAssets(start.Yesterday(), false).GetAwaiter().GetResult() == false)
                throw new Fail("Couldn't load all assets");

            if (assets.getSelected().Count() ==0)
                Log.info("LOADER", "No assets configured");
            else
                Log.info("LOADER", "Loader configured for (" + assets.getSelected().Count() + ") assets");


            using (var c = crono.start("FeatureSetBuilding"))
            {
                if (this.dataset == null)
                    throw new Fail("Model not compatible (" + this.model.GetType().Name + ")");

                this.model.setVarsFromParams(pPad.parms);

                if (this.cramos.mod<Spooler>().start(start, stop, spool, true) == false)
                    return null;



             /*
                if (this.model.dataset.Size == 0)
                    throw new Fail("Couldn't featurize model ("+this.model.GetType().Name+")");
               */   


                Log.info("LOADER", "FeatureSet building took (" + c.getPrettyRuntime() + ") for (" + (this.dataset?.Count ?? 0) + ") datapoints");
            }

            Log.info("ModelFeeder", "ModelFeeder exit guard freedom ("+this.exitGuard.CurrentCount+")");

            this.exitGuard.Wait();

            Log.info("ModelFeeder", "ModelFeeder passed exit guard");

            return this.model;
        }
         
        private bool setupState(Fabric.Pad pP, DateTimeOffset pStart, DateTimeOffset pStop)
        {

            this.cramos.clock.setVirtualClockTo(Utils.roundToDay(pStart), null, false);

            this.feed.reset();


            this.discovery = new UnifiedModelDiscovery();
            this.registry = new ModelRegistry();
            this.featureSet = new CompiledFeatureSet();

            var modelName = pP.model;

            pP.parms.featurize = this.model.GetType().Name;
            
            discovery.DiscoverAndRegister("First", this.model, this.feed, registry);
            discovery.PrintDiscoveryTree();

            featureSet.AddDiscovery("first", discovery.GetAllReceivers());
            featureSet.Compile();
            featureSet.PrintFeatureReport();
            
            registry.PrintRegistry();

            
            this.dataset = new FeatureDataSet(featureSet.featureNames.ToArray());
            this.dataset.initLabelContext(1); // FXTODO
             
            pP.dataset = this.dataset;

            return true;
        }
    }
}
