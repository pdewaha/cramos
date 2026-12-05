using Dapper;
using MathNet.Numerics;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class debug : Command
    {
        async public Task<bool> lastrun()
        {

            var res = this.cramos.db.Scalar("SELECT max(id) from run");

            if (res.HasValue)
                Log.console("Last run: " + res.Value);
            else
                Log.console("No runs yet");

            return true;
        }

        async public Task<bool> history()
        {
            int i = 1;
            foreach (var item in this.cramos.mod<Interactive>().getHistory().Reverse<string>())
            {
                Log.console((i++ + ".").PadLeft(6) + item);
            }

            return true;
        }

        async public Task<bool> pop()
        {



            /*
            foreach (var a in assets.Distinct())
            {

                var t = new DatasetSubscriptions()
                {
                    created = Cramos.RealNow(),
                    downloads = true,
                    historisation = false,
                    enabled = true,
                    type = "asset",
                    id = a.ToUpper()
                };

                Cramos.get().db.upsert<DatasetSubscriptions>(t);
            }


            foreach (var a in exchanges.Distinct())
            {

                var t = new DatasetSubscriptions()
                {
                    created = Cramos.RealNow(),
                    downloads = true,
                    historisation = false,
                    enabled = true,
                    type = "exchange",
                    id = a
                };

                Cramos.get().db.upsert<DatasetSubscriptions>(t);
            }

            foreach (var a in trades.Distinct())
            {
                if (a.match(assets))
                    continue;

                var t = new DatasetSubscriptions()
                {
                    created = Cramos.RealNow(),
                    downloads = true,
                    historisation = false,
                    enabled = true,
                    type = "asset",
                    id = a.ToUpper(),
                    feeds = new string[] { "liquidations", "derivative_ticker", "quotes", "trades" }//'incremental_book_L2',
                };

                Cramos.get().db.upsert<DatasetSubscriptions>(t);
            }
            */
            return true;
        }


        public override void help()
        {
            Log.console("debug wire");
            Log.console("debug plans");
            Log.console("debug version");
            Log.console("debug accounts");
            Log.console("debug replay <runid>  # on planner only");
            Log.console("debug logged");

        }

        async public Task<bool> historisable()
        {
            var dm = new DataSetManager();

            var pairs = dm.getPairs();

            Log.console("Historisable pairs");

            foreach (var p in pairs)
                if (p.historisation)
                    Log.console(p.symbol + "@"+p.exchange+" historisable");

            Log.console("done");
            return true;
        }


        async public Task<bool> logged()
        {
            Cramos.get().db.setLogged(true);
            return true;
        }

            async public Task<bool> accounts()
        {

            var m = new Matrix(16);

            foreach (var exchange in this.mod<Exchanges>().getExchanges())
            {
                foreach (var item in await exchange.Value.getAccountInformation())
                {
                    m.add("XCHG", exchange.Key.ToString());
                    m.add("SACCOUNT", item.subaccount);
                    m.add("QUOTE", item.quote);
                    m.add("BUDGET", item.budget.R());
                    m.add("FREE", item.free.R());
                     
                }
            }


            m.printVertical();

            return true;
        }

        async public Task<bool> wire()
        {

            this.cramos.mod<Network>().toggleVerbose();

            return true;
        }

        async public Task<bool> version()
        {

            Log.console("Version: "+Settings.VERSION);

            return true;
        }

        async public Task<bool> replay(string pID)
        {
            this.Assert((this.cramos is Planner) == false, "Replay only supported on real planner instance");
            this.Assert(pID.isNumeric() == false, "Need numeric id of runner");

            var run = this.db.get<Run>(long.Parse(pID));

            this.Assert(run == null, "Couldn't find run (" + pID + ")");

            this.mod<Processes>().request(run, true);

            return true;
        }


        async public Task<bool> latency()
        {
            return await this.cramos.mod<Exchanges>().getExchangeFor(ExchangeClient.EXCHANGE.BBS).measureLatency(4);
        }

        /*
        async public Task<bool> setbudget(string pAmount)
        {
            decimal budget;

            Log.console("Current budget in runner (" + this.mod<Accounting>().getRunnerBudget() + ")");

            if (decimal.TryParse(pAmount.Trim(), out budget) == false)
                throw new Fail("Couldn't parse budget amount");

            var result = this.mod<Accounting>().setBudget(budget);

            Log.console(result ? "Success" : "Failed, maybe not enough available");

            return result;
        }
        */

        async public Task<bool> plan()
        {
            return await this.plans();
        }

        /*
        async public Task<bool> cluster()
        {
            var result = await this.cramos.mod<Cluster>().getNodeDetails();

            if (result == null || result.Count == 0)
            {
                Log.console("No active cluster found");
                return false;
            }

            //Log.info("CLUSTER", "Cluster has (" + result.Count + ") active nodes with reserved budget (" + result.Sum(x => x.budget) + ")\n");

            int count = 0;
            foreach (var node in result)
            {
                Log.info("CLUSTER", node.ToString());
                count++;
            }

            Log.console("Count " + count, true, false);

            return true;

        }*/

        async public Task<bool> wipe()
        {

            this.db.execute("DELETE FROM run where exitcode is not null");
            this.db.execute("DELETE FROM plan where finished is not null");

            return true;
        }

            async public Task<bool> setleverage(string pLeverage)
        {

            if (pLeverage == null || pLeverage.Length == 0 || Utils.isDouble(pLeverage.Trim()) == false)
                throw new Fail("Invalid leverage");

            double leverage = double.Parse(pLeverage.Trim(), CultureInfo.InvariantCulture);

            var result = await this.cramos.mod<Broker>().setLeverage((decimal)leverage);

            Log.console(result ? "Success" : "Failed");

            return result;
        }
        async public Task<bool> plans()
        {

            var sql = @"
                        SELECT * 
                        FROM plan
                        WHERE finished is null or finished > now() - interval '24 hours' 
                        ORDER BY id ASC";

            var result = this.db.Query<PlanData>(sql, new { });

            if (result == null || result.Count == 0)
            {
                Log.console("No active or recent plans found");
                return true;
            }

            int count= 0; 
            foreach (var plan in result) {


                var span = new TimeSpan(0, 0, (int)(Cramos.RealNow() - (plan.finished ?? Cramos.RealNow())).TotalSeconds);

                var message = "[" + plan.id + "]".PadRight(3);

                message += (Utils.TimeSpanToLiteral(span)+" ago").PadRight(10);

                message += "Plan (" + plan.tag +") with name (" + (plan.label ?? "NoName")+") ";

                if (plan.finished.HasValue)
                {
                    message += "<FINISHED>";

                    if (plan.progress < 1)
                        message += ", stuck at progress <" + plan.progress.Percent() + ">, had <"+plan.getDPS().R(0)+" dp/s>";
                } else
                {
                    if (plan.progress == 0)
                        message += " not started yet";
                    else
                            {
                        message += "with progress <" + plan.progress.Percent() + ">";

                        message += ", ETA <" + Utils.TimeSpanToLiteral(plan.getETA()) + ">";

                        message += ", had <"+plan.getDPS().R(0)+" dp/s> ";
                    }
                }

                message += ", runtime <"+Utils.TimeToPretty(new TimeSpan(0,0,(int) ((plan.finished ?? Cramos.RealNow())-plan.created).TotalSeconds))+">";
                                   
                Log.console(message);

                count++;
            }

            Log.console("Count "+count);


            return true;
        }

        /*
        async public Task<bool> test(string pSymbol)
        {

            var asset = this.cramos.getAssets().get(pSymbol, Exchange.EXCHANGE.FTX).load(Cramos.RealNow());

            if (asset == null)
            {
                Log.console("Asset not found");
                return false;

            }

            var result = await TradeDesk.get().sellOrder(asset, asset.price*1.1d, 0.5);

            if (result.isSuccess() == false)
            {
                Log.info("CONSOLE", "Couldn't place sell order: " + result.getMessage());
                return false;
            }

            Log.info("TRADE", "Successfully opened sell order");

            return true;
        }

        */
        async public Task<bool> order(string pExchange, string pSymbol, string pAmount, string pProfit, string pStopLoss)
        {

            /*
            //var asset = this.cramos.getAssets().get(pSymbol, );

            var asset = this.cramos.getAssets().get(pSymbol, Utils.parseEnumAs<Exchange.EXCHANGE>(pExchange)).load(Cramos.RealNow());

            if (asset == null)
            {
                Log.info("CONSOLE", "Asset not found");
                return false;
            }

            if (pAmount.EndsWith("$") == false)
            {
                Log.info("CONSOLE", "Please specify budget, or use order help");
                return false;
            }

            var budget = decimal.Parse(pAmount.Substring(0, pAmount.Length - 1));

            if (pProfit.EndsWith("%") == false || pProfit.StartsWith("+") == false)
            {
                Log.info("CONSOLE", "Please specify takeprofit, or use order help");
                return false;
            }

            var takeProfit = double.Parse(pProfit.Substring(1, pProfit.Length - 2)) * 0.01;

            if (pStopLoss.EndsWith("%") == false || pStopLoss.StartsWith("-") == false)
            {
                Log.info("CONSOLE", "Please specify stoploss, or use order help");
                return false;
            }

            var stopLoss = double.Parse(pStopLoss.Substring(1, pStopLoss.Length - 2)) * 0.01;

            if (this.cramos.mod<Accounting>().getFreeBudget() < budget)
            {
                Log.info("CONSOLE", "Not enough budget");
                return false;
            }

            var takerFee = this.cramos.mod<Accounting>().getTakerFeeForAsset(asset.id) * budget;

            var makerFee = this.cramos.mod<Accounting>().getMakerFeeForAsset(asset.id) * budget;

            Log.info("CONSOLE", "Buying (" + asset.getExchange().ToString() + ":" + asset.fqsymbol + ") at (" + asset.price + ") with makerCost (" + makerFee + "$) and takerCost (" + takerFee + "$)");

            Log.info("CONSOLE", "TakeProfit triggers with gains of (" + (takeProfit * budget) + "), with stoploss triggered with loss of (" + (stopLoss * budget) + ")");


            var result = await TradeDesk.get().openLong(asset, asset.price, takeProfit, stopLoss, budget);
            if (result.isSuccess() == false)
            {
                Log.info("CONSOLE", "Couldn't place order: " + result.getMessage());
                return false;
            }
            */
            return true;
        }

    }
}
