using CryptoExchange.Net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class Assets : co
    {
        private List<Asset> assets;
        private SymbolCache symbols;
        private AssetPolicy policy;

        public Assets(AssetPolicy pPolicy)
        {
            this.policy = pPolicy;
            this.symbols = new SymbolCache();
            this.assets = new List<Asset>();
        }

        public Assets(AssetPolicy pPolicy, List<Asset> pAssets)
        {
            this.policy = pPolicy;
            this.symbols = new SymbolCache(pAssets);
            this.assets = pAssets;

        }
 
        public AssetPolicy getPolicy()
        {
            return this.policy;
        }

        public string lookup(long pID)
        {
            return this.symbols.idCache[pID].fqsymbol;
        }


        public void enableWhitelisted(bool pSave=false)
        {
            foreach (var asset in this.getSelected())
            {
                if (asset.hasFlags(Asset.FLAGS.WHITELISTED))
                {
                    asset.setFlag(Asset.FLAGS.ENABLED, true);
                    if (pSave)
                    {
                        this.cramos.db.save(asset);
                    }
                }
            }
        }

        async virtual public Task<bool> preloadAssets(bool pOnlyWhitelist, bool pOnlySanes)
        {

            var assets = this.db.loadAssets();

            if (assets.Count == 0)
            {
                Log.error("ASSETS", "No assets in system");
                //return false;
            }

            foreach (var asset in assets)
            {
                if ((asset.isWhitelisted || pOnlyWhitelist == false) && (asset.hasFlags(Asset.FLAGS.SANE) || pOnlySanes == false))
                    this.add(asset);
                else
                {
                    Log.debug("ASSETS", "Skipping asset (" + asset.fqsymbol + ") during preload");
                }
            }
            
            return true;
        }

        async virtual public Task<bool> loadAssets(DateTimeOffset pSyncPoint, bool pForceCoherence)
        {
            if (this.assets.Count == 0)
            {
                Log.debug("ASSETS", "Load assets failed, as there were no assets loaded");
                return false;
            }            

            int count = 0;
            foreach (var item in this.getSelected(Asset.FLAGS.WHITELISTED))
            {
                if (pForceCoherence && item.hasFlags(Asset.FLAGS.SANE) == false)
                {
                    Log.warning("ASSETS", "Couldn't load asset (" + item.fqsymbol + ") it is flagged not sane");
                    return false;
                }

                var asset = this.cramos.mod<AssetLoader>().loadAsset(item.id, pSyncPoint);
                if (asset != null)
                {
                    if (pForceCoherence && asset.checkForCompleteness(Cramos.get().config.socialEnabled) == false)
                    {
                        Log.warning("ASSETS", "Couldn't load asset (" + item.fqsymbol + ") completness check failed");
                        return false;
                    }

                    this.add(asset);
                }
                else
                {
                    Log.warning("ASSETS", "Couldn't load asset (" + item.fqsymbol + ") at syncpoint (" + pSyncPoint.R() + ")");
                    return false;
                }
                
                count++;
            }
            
            Log.debug("ASSETS", "Loaded (" + count + ") assets");

            return true;
        }
        public Assets getUsingPolicy(List<Asset> pAssets)
        {
            return new Assets(new AssetPolicy(pAssets.ToSymbols()), this.getAll(null));
        }

        public Assets getUsingPolicy(params string[] pPatterns)
        {
            return new Assets(new AssetPolicy(new List<string>(pPatterns.Select(x => x.RemoveSpecialCharacters()))), this.getAll(null));
        }

        public Assets getUsingPolicy(List<string> pPatterns)
        {
            return new Assets(new AssetPolicy(new List<string>(pPatterns.Select(x => x.RemoveSpecialCharacters()))), this.getAll(null));
        }

        public Assets getUsingPolicy(AssetPolicy pPolicy)
        {
            return new Assets(pPolicy, this.getAll(null));
        }

        public bool checkForCompleteness(bool pUseSocial)
        {
            foreach (var asset in this.getSelected())
            {
                if (asset.checkForCompleteness(pUseSocial) == false)
                {
                    Log.info("CRAMOS", "Asset (" + asset.fqsymbol + "), (" + asset.id + ") is not complete");
                    asset.setFlag(Asset.FLAGS.SANE, false);
                }
                else
                    asset.setFlag(Asset.FLAGS.SANE, true);
            }

            return true;
        }

        /*
        public List<long> generateWhitelist(bool pOnlyEnabled = true)
        {
            lock (this.assets)
            {
                return this.getSelected(pOnlyEnabled).Select(x => x.id).ToList();
            }


        }
        
        public long? getID(string pSymbol, ExchangeClient.EXCHANGE pExchange)
        {
            lock (this.assets)
            {
                return this.assets.Where(x => x.Value.exchange == (int)pExchange && x.Value.symbol == pSymbol).Select(x => x.Value.id).FirstOrDefault();
            }  
        } 
        */

        public void add(Asset pAsset)
        {
            lock (this.assets)
            {
                this.assets = this.assets.Where(x=>x.id!=pAsset.id).ToList();
                this.assets.Add(pAsset);
                this.symbols.add(pAsset);
            }
        }

        public Asset get(string pSymbol, ExchangeClient.EXCHANGE? pExchange =null)
        {
            lock (this.assets)
            {
                return this.symbols.get(pSymbol, pExchange);
            }

            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Asset get(long pID)
        {
            return this.symbols.get(pID);           
        }

        /*
        public bool has(string pSymbol)
        {
            lock (this.assets)
            {
                if (this.assets.ContainsKey(pSymbol.ToUpper()))
                    return true;


                return this.assets.Where(x => x.Value.coin.ToUpper() == pSymbol.ToUpper()).Count() > 0;
            }

            return false;
        }*/

        public List<Asset> getAll(Asset.FLAGS? pFlags=null)
        {
            lock (this.assets)
            {
                return this.assets.Where(x => pFlags==null || x.hasFlags(pFlags)).ToList();
            }

            return null;
        }

        //public List<Asset> getSelected(bool pFilterUnqualified = true, bool pFilterDefect = true, bool pFilterBlackListed = true)
        public List<Asset> getSelected(Asset.FLAGS? pFlags = null)
        {
            lock (this.assets)
            {
                var all = getAll(pFlags);
                return all.Where(x => this.policy.isMatch(x)).ToList();
            }

            return null;
        }
         


        public override string ToString()
        {
            return String.Join(",", this.getSelected().ToSymbols());
        }

        public int Reduce(Func<Asset, bool> pSelector)
        {
            var size = this.assets.Count;

            this.assets = this.assets.Where(pSelector).ToList();

            return size-this.assets.Count;
        }


        public bool setFlags(Asset.FLAGS pFlags, bool pEnabled, Cramos.ENV pEnv)
        {
            string sql = null;

            if (pEnabled)
                sql = "UPDATE asset SET flags = flags | @flag WHERE id in ({0})";
            else
                sql = "UPDATE asset SET flags = flags & (~@flag) WHERE id in ({0})";

            var idlist = string.Join(",", this.getSelected().ToIDs());
            sql = string.Format(sql, idlist);

            var test = (pEnv==Cramos.ENV.ALL || pEnv==Cramos.ENV.TEST) ? this.db.execute(sql, new { flag = (int)pFlags }) : 0;
            var lab = (pEnv == Cramos.ENV.ALL || pEnv == Cramos.ENV.LAB) ? this.db.execute(sql, new { flag = (int)pFlags }) : 0;
            var prod = (pEnv == Cramos.ENV.ALL || pEnv == Cramos.ENV.PROD) ? this.db.execute(sql, new { flag = (int)pFlags }) : 0;

            Log.debug("ASSETS", "Set " + pFlags.ToString() + " to (" + pEnabled + ") for (" + this.getSelected().ToSymbols(true).limit(99) + ") with (" + test + ") affected, in lab (" + lab + "), in prod (" + prod + ")");

            return true;
        } 
    }
}
