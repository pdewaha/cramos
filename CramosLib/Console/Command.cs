using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Cramos.Cramos;

namespace Cramos.Commands
{
    abstract public class Command : co
    {
        protected Cramos cramos;
        private DB db=> cramos.db;
        private Config config => cramos.config;
        protected Logger logger => this.cramos.mod<Logger>();

        protected Broker broker => this.cramos.mod<Broker>();

        protected ConsoleParser parser;


        public Command()
        {

        }
        /*
        public virtual bool notify(Update pUpdate)
        {
            Bus.notify(pUpdate);
            return true;
        }
        */
        public void Assert(bool pFailTest, string pErrorMessage)
        {
            if (pFailTest)            
                throw new Fail(pErrorMessage);
            
        }
        async protected Task<Assets> reloadBy(params string[] pFilter)
        {
            var assets = await this.preload(pFilter);

            if (assets == null)
                throw new Fail("Can't find assets");

            //  Log.console("Assets loaded: " + string.Join(", ", assets.getSelected().ToSymbols(true)));

            return assets;
        }
        protected Cramos.ENV evalEnv(string pEnv)
        {
            if (pEnv == null)
                throw new Fail("Please specify ENV");

            try
            {
                return Enum.Parse<Cramos.ENV>(pEnv, true);
            }
            catch (Exception e)
            {
            }

            throw new Fail("Please specify LAB or PROD");
        }


        async protected Task<bool> setProperty(string pFilter, bool pEnabled, Cramos.ENV pEnv, Asset.FLAGS pFlags)
        {
     
            var policy = await reloadBy(pFilter);
         
            var elements = this.cramos.getAssets().getUsingPolicy(pFilter);

            if (elements.getSelected().Count() == 0)
            {
                Log.console("Couldn't find any assets with (" + pFilter + ")");
            }
            else
            {
                elements.setFlags(pFlags, pEnabled, pEnv);
                this.reloadBy("*");
            }

            return true;
        }
        async protected Task<bool> setProperty(string pFilter, string pEnabled, string pEnv, Asset.FLAGS pFlags)
        {
            return await setProperty(pFilter, pEnabled.matchYes(), Utils.parseEnumAs<Cramos.ENV>(pEnv), pFlags); 
        }

        async protected Task<Assets> preload(params string[] pFilter)
        {
            if (await this.cramos.getAssets().preloadAssets(false, false) == false)
                throw new Exception("Couldn't load assets");

            var policy = this.cramos.getAssets().getUsingPolicy(pFilter.ToArray());

            if (policy.getSelected().Count == 0)
            {
                Log.console("No assets found using filter (" + pFilter.limit(999) + ")");
                return null;
            }


            return policy;
        }

        protected (Strategy strat, Params parms) parseStrat(string[] pTokens, int pSkip = 1)
        {
            if (pTokens.Length < pSkip)
                throw new Fail("Not enough parameters");

            var s = Strategy.fromDB(pTokens[0]);
            if (s == null)
                throw new Fail("Strategy (" + pTokens[0] + ") not found");

            var parms = this.getParms(pTokens.Skip(pSkip).ToArray());
            if (parms == null)
                throw new Fail("Parameters failed");

            Log.console("\nStrategy (" + (s.label ?? "<NOLABEL>") + ") with id (" + s.id + ") selected");

            return (s, parms);
        }
        private string[] normalizeTokens(string[] pTokens, bool pAutomateWorkitems)
        {
            var tokens = pTokens;

            if (tokens.Length == 0)
                    return tokens;

            // "ASSET(
            if (pAutomateWorkitems && tokens.Last().ToLower().StartsWith("workitems") == false && tokens.Last().Contains("=")==false)
            {
             //   if (AssetPolicy.isSupportedKeyword(tokens.Last()))
           //     {
                    var pattern = tokens.Last();

              //      if (AssetPolicy.isSupportedKeyword(pattern) == false && pattern.Contains("*") == false)
              //          pattern += "*";

                    tokens[tokens.Length - 1] = "workitems=assets(" + tokens.Last() + ")";
         //       }
            }

            return tokens;
        }

        protected Params getParms(string[] pTokens, bool pAutomateWorkitems=true)
        {


            var tokens = this.parse(this.normalizeTokens(pTokens, pAutomateWorkitems)).GetAwaiter().GetResult();
            if (tokens == false)
                return null;

          
                var parms = new Params();
                parms.livelog = parms.livelog || this.cramos.isTest();
                var fillList = new Params[] { parms };

                foreach (var item in fillList)
                {
                    if (this.parser.fill(item) == false)
                    {
                        Log.console("Parsing failed");
                        return null;
                    }
                }

                return parms;       

            return null;
        }
        public async Task<bool> run (Run pRun, bool pForceNow=false)
        {
            return this.cramos.mod<Processes>().request(pRun, pForceNow);
        }

        async public Task<bool> parse(string[] pTokens)
        {
            this.parser = new ConsoleParser(this.cramos);
            /*
            if (pTokens.Count() == 0)
            {
                Log.console("Wrong usage");
                return false;
            }
            */
            
            if (await parser.parse(pTokens, Cramos.get().getAssets()) == false)
            {
                Log.console("Failed parsing..");
                return false;
            }

            return true;
        }

        public bool requestConfirm(string pMessage = null, Params pParams=null)
        {
            var result = this.cramos.mod<Konsole>().requestConfirmation(pMessage, pParams);

            if (result == false)
                Konsole.info("Confirmation failed, doing nothing..");

            return result;
        }

        public void init(Cramos pCramos)
        {
            this.cramos = pCramos;
        }

        public virtual string howto()
        {
            return "No howto available for (" + this.GetType().Name + ")";
        }

        public virtual void help()
        {
            Log.console("No help available for (" + this.GetType().Name + ")");
        }
    }
}
