using Dapper;
using Dapper.Contrib.Extensions;
using Microsoft.ML.AutoML.CodeGen;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Cramos
{

    public class Accounting : Module
    {
        private Dictionary<(ExchangeClient.EXCHANGE exchg, string quote), Account> accounts;

        private decimal budget;
        private decimal usedBudget;
        private Dictionary<long, decimal> costs;
        private bool adjustBudgetByTradesPerformance;
        private decimal savings;
        private string quote;

        public Accounting(Cramos pCramos) : base(pCramos)
        {
            this.accounts = new Dictionary<(ExchangeClient.EXCHANGE exchg, string quote), Account>();
            this.costs = new Dictionary<long, decimal>();
            this.budget = 0;
            this.usedBudget = 0;
            this.adjustBudgetByTradesPerformance = true;

        }

        async public override Task<bool> init()
        {
 
            return true;
        }

        async public override Task<bool> start()
        {
            if (await base.start() == false)
                return false;
                 
            return true;
        }

        public bool setBudget(string pQuote, Decimal pBudget)
        {
            this.quote = pQuote;

            if (this.cramos.isTest() == false)
            {
                var sharePerRunner = ((decimal)this.cramos.config.maxBudgetSharePerRunner);

                foreach (var item in this.accounts.Where(x=>x.Value.quote.match(pQuote)))
                {
                    if (item.Value.free * sharePerRunner < pBudget)
                    {
                        Log.error("TRADER", "Not enough available budget ("+item.Value.free+") on ("+item.Key.exchg+") vs requested (" + pBudget + ") with sharePerRunner ("+sharePerRunner+")");
                        return false;
                    }
                }
            }


            this.budget = pBudget;

            if (pBudget > 0)            
                Log.debug("ACCOUNTING", "Setting accounting budget to (" + pBudget.R() + ") vs cash on exchanges ("+this.getTotalCashOnExchanges()+")");
            /*
            {
                Log.info("ACCOUNTING", "Disabling real trading as user defined budget is 0");
                //   this.mod<Decider>().setTradingEnabled(false);
            }
            else*/

            return true;
        }

        public decimal getRunnerBudget() => this.budget;
        
        // Virtual savings
        public decimal getSavings() => this.savings;

        //public decimal getFreeBudget() => this.getTotalCash() - this.getRunnerFreeBudget();

        public decimal getFreeBudgetFor(Asset pAsset)
        {
            if (pAsset.quote.match(this.quote) == false)
                return 0;

            return Math.Min(this.getRunnerFreeBudget(), this.getAccountFor(pAsset).free); //this.getTotalCash() - this.getRunnerFreeBudget();
        }

        public decimal getRunnerFreeBudget() => this.budget - this.usedBudget;

        public decimal getTotalCashOnExchanges()
        {
            var budget = this.accounts.Count() == 0 ? 0 : this.accounts.Where(x=>x.Value.quote==this.quote).Sum(x => x.Value.free);

            //Log.debug("ACCOUNTING", "Evaluated Total budget to (" + budget + ")");

            return budget;
        }


        public void wipeAccounts()
        {
            this.cramos.db.execute("DELETE FROM pnl where runid=@runid", new { runid = this.cramos.getRunID() });
        }

        public void setAccounts(List<Account> pAccounts)
        {
            this.accounts = pAccounts.ToDictionary(x=>(x.getExchange(), x.quote), x => x);

            
        }

        public Account getAccountFor(Asset pAsset)
        {
            return this.getAccountFor(pAsset.getExchange(), pAsset.quote);
        }
        private Account getAccountFor(ExchangeClient.EXCHANGE pX, string pQuote)
        {
            var key = (pX, pQuote);
            if (this.accounts.ContainsKey(key) == false)
                this.accounts.Add(key, new Account(pX, pQuote, this.cramos.getAccount()));

            return this.accounts[key];
        }

        async public Task<bool> Synchronize()
        {
            try
            {
                var exchanges = this.cramos.mod<Exchanges>().getExchanges();

                foreach (var item in exchanges)
                {
                    var result = await item.Value.getAccountInformation();

                    if (result == null)
                    {
                        Log.error("ACCOUNTING", "Couldn't receive account information from exchange ("+item.Key+")");
                        return false;
                    }

                    foreach (var acc in result)
                    {
                        var a = this.getAccountFor(acc.getExchange(), acc.quote);

                        a.budget = acc.budget;
                        a.updated = Cramos.Now();
                        a.free = acc.free;
                        a.maxleverage = acc.maxleverage;

                        if (item is SimExchangeClient == false)
                            this.db.upsert<Account>(a);

                        if (a.leverage == 0)
                            a.leverage = acc.leverage;
                    }
                }
            }
            catch (Exception e)
            {
                Log.error("CRAMOS", "Couldn't sync exchange accounts ("+e.Message+")", e);
                return false;
            }

            return true;
        }



        public decimal getTakerFeeForAsset(long pID)
        {
            var asset = this.cramos.getAsset(pID);
            if (asset != null)
                return asset.takerfee;

            return 0;
        }

        public decimal getMakerFeeForAsset(long pID)
        {
            var asset = this.cramos.getAsset(pID);
            if (asset != null)
                return asset.makerfee;

            return 0;
        }
        
        public override Task close()
        {
            if (this.costs.Count()>0)
                Log.info("ACCOUNTING", "Accounting still has open reservations ("+this.costs.Count()+")");

            return base.close();    
        }


        private void accountPNL(Asset pAsset, PNL pPnl)
        {
            var pnl = pPnl.pnl;

            if (LogBook.isEnabled())
            {
                LogBook.entry.pnl = (double)pnl;
            }

            if (pnl > 0)
            {
                savings += pnl * Settings.PROFIT_SAFETY_FACTOR;
                Counters.get().Savings = (int)savings;                
            }

            if (adjustBudgetByTradesPerformance)
            {
                if (pnl > 0)
                    budget += pnl * (1 - Settings.PROFIT_SAFETY_FACTOR);
                else
                    budget += pnl;
            }

#if !RELEASE
            Log.client("Accounting PNL ("+pnl+") for ("+pAsset.fqsymbol + ") with used budget now (" + this.usedBudget + ") with (" + this.costs.Count() + ") positions active");
#endif
        }


        public override bool receiveUpdate(iUpdate pUpdate)
        {
      
            if (pUpdate is BrokerUpdate && pUpdate.isLocal())
            {
                var update = pUpdate as BrokerUpdate;

                var asset = this.cramos.getAsset(update.asset.Value);
                var position = asset.position;

                this.costs[update.asset.Value] = Math.Abs(position.getExposure()) / this.getAccountFor(asset).leverage;

                if (this.costs[update.asset.Value]==0)
                    this.costs.Remove(update.asset.Value);    

                this.usedBudget = this.costs.Values.Sum();

                Counters.get().Budget = (double) this.usedBudget;

                if (update.pnl != null)
                    this.accountPNL(asset, update.pnl);
                else
                {
#if !RELEASE
                    Log.client("Adding/syncing budget, with reserved now (" + this.usedBudget.R() + ") with (" + this.costs.Count() + ") positions active with asset exposure (" + asset.position.getExposure() + ")");
#endif
                }
            }

            return base.receiveUpdate(pUpdate);       
        }

        public List<Account> getAccounts()
        {
            return this.accounts.Values.ToList();
        }     
    }
}
