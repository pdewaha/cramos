using Cramos.Commands;  
using MathNet.Numerics;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class StrategyManager : co
    {        
        public UniqueAssetStrategy template;
        public ModelRegistry registry;
        public Dictionary<string, UniqueAssetStrategy> strategies;
        public string quote;

        public StrategyManager()
        {
            this.strategies = new Dictionary<string, UniqueAssetStrategy>();    
        }
       

        public bool load(Params pParameters)
        {
            Strategy pack = null;

            var parms = pParameters;
            var strategyParm = pParameters?.strategy;
            
            if (strategyParm == null)
                throw new Fail("No valid simulation strategy");

            if (Utils.classExists<UniqueAssetStrategy>(strategyParm) == false)
            {
                pack = Strategy.fromDB(strategyParm);
                if (pack == null)
                    throw new Fail("Couldn't load simulator logic through pack (" + strategyParm + ")");

                strategyParm = pack.strategy;
                parms = pack.parameters.cloneAndMerge(pParameters);
            }

            if (Utils.classExists<UniqueAssetStrategy>(strategyParm) == false)
                throw new Fail("Strategy logic ("+strategyParm+") not found");

            Type type = Utils.getTypeFor(strategyParm);

            this.template = (UniqueAssetStrategy)Activator.CreateInstance(type, pParameters.cloneAndMerge());
            this.template.parms = parms;
            this.template.setVarsFromParams(pParameters);

            this.registry = new ModelRegistry();

            if (this.isValid() == false)
                throw new Exception("Strategy validation test failed");

            this.quote = this.assets.Select(x => x.quote).First();

            return this.init();
        }

        public bool isValid()
        {
            var assetQuotes = this.assets.Select(x => x.quote).Distinct();
            if (assetQuotes.Count() > 1)
                throw new Exception("Have (" + assetQuotes.limit(9) + ") different asset quotes, supporting only 1");

            return true;
        }


        protected List<Asset> assets => this.cramos.getAssets().getSelected(Asset.FLAGS.WHITELISTED | Asset.FLAGS.ENABLED | Asset.FLAGS.SANE);
        private bool init()
        {
            
            foreach (var asset in assets)
                this.spawnFor(asset);

            Log.debug("DECIDER", "Strategy manager allocated (" + assets.Count() + ") asset strategies");

            var mute = Cramos.get().isMute() && this.template.flags.HasFlag(IStrategy.FLAGS.VERBOSE);

            if (this.template.flags.HasFlag(IStrategy.FLAGS.MUTE))
                mute = true;

#if RELEASE
            if (this.template.flags.HasFlag(IStrategy.FLAGS.MUTEIFRELEASE))
                mute  = true;
#endif

            Cramos.get().setMute(mute);

            foreach (var s in this.strategies.Values)
            {
                if (s.flags.HasFlag(IStrategy.FLAGS.WIPEPOSITIONS))
                {
                    if (this.cramos.isTest())
                        this.cramos.db.Query("DELETE FROM pnl WHERE runid=@runid", new { runid = Cramos.get().getRunID() });

                    Log.info("SMNG", "Resetting asset positions");                    
                }

                //s.agent.wipe();
            }


            /* FXTODO 
            this.registry.registerFeeds(this.mod<Feed>(), true);

            foreach (var item in this.registry.getModels())
                if (item.model is MLModel)
                    (item.model as MLModel).loadModels();
            */
            return true;
        }

        public UniqueAssetStrategy spawnFor(Asset pAsset)
        {
            var parms = (new Params() { workitems = new string[] { pAsset.fqsymbol } }).cloneAndMerge(this.template.parms);
            var strategy = (UniqueAssetStrategy)Activator.CreateInstance(this.template.GetType(), parms);
            strategy.setVarsFromParams(parms);
            this.strategies.Add(pAsset.fqsymbol, strategy);

            strategy.registry = this.registry;
            strategy.policy = new AssetPolicy(pAsset.fqsymbol);            
            strategy.label = pAsset.fqsymbol + "@" + strategy.GetType().Name;

            if (strategy is UniqueAssetStrategy)
                strategy.asset = pAsset;


            //strategy.init();

            return strategy;
        }

        public void close()
        {
            Log.debug("STRATMAN", "Closing strategy manager");
            
        }
        /*
        public void log()
        {
            Log.console("\nActivites on ("+this.strategies.Count()+") strategies\n");

            var m = new Matrix(16);

            var types = this.strategies.Values.SelectMany(x=>x.counters.Keys.ToArray()).Distinct();
            foreach (var strategy in this.strategies.Values) {

                m.add("STRATEGY", strategy.GetType().Name, -1);
                m.add("SYMS", strategy.symbols, -1);
                m.add("LABEL", strategy.label ?? "-", -1);
                m.add("DATAPOINTS", strategy.datapoints.R(), -1);

                foreach (var co in types)                
                    m.add(co.ToString(), strategy.counters.ContainsKey(co) ? strategy.counters[co].R() : "", -1);                
            }

            m.printVertical();
        }
        */
    }
}
