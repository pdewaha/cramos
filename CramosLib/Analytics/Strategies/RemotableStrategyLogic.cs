using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    abstract public class RemotableStrategyLogic : StrategyTraits 
    {
        public RemotableStrategyLogic() : base() { }
        public RemotableStrategyLogic(Params pParams, BrokerAgent pAgent=null) : base(pParams, pAgent)
        {
        }

  

        public override void init()
        {
            base.init();   
        }
 
        private bool amIConcerned(BotUpdate pUpdate)
        {

            if (pUpdate.parms.id.HasValue == false && pUpdate.parms.strategy == null && (pUpdate.parms.workitems == null || pUpdate.parms.workitems.Count() == 0))
                return true;

            if (pUpdate.parms.id.HasValue && Cramos.get().getRunID() == pUpdate.parms.id)
                return true;

            if (pUpdate.parms.strategy != null && this.GetType().Name.ToLower() == pUpdate.parms.strategy.ToLower().Trim())
                return true;

            if (pUpdate.parms.workitems != null && pUpdate.parms.workitems.Count() > 0 && this.asset != null && this.asset.matches(pUpdate.parms.workitems[0]))
                return true;

            return false;
        }

        public override bool receiveUpdate(iUpdate pUpdate)
        {
            base.receiveUpdate(pUpdate);

            if ((pUpdate is BotUpdate)==false || this.amIConcerned(pUpdate as BotUpdate) == false)
                return false;

            var update = pUpdate as BotUpdate;

            if (update.type == (int)BotUpdate.TYPE.LOG)
            {
                Bus.broadcast(this.asset.position.ToString());
            }

            if (update.type == (int)BotUpdate.TYPE.EXIT)
            {                    
                Log.info("REMOTE", "Exiting strategy based on user request");
                Bus.notify(new MaterializedHistoryEnded());
            }

            if (this.asset == null)
                return false;

            if (update.type == (int)BotUpdate.TYPE.RESET)
            {
                Cramos.get().mod<Broker>().resetAsset(this.asset).GetAwaiter().GetResult();

                return true;
            }


            if (this.agent == null) 
            {
                Log.error("REMOTE", "Received command have no agent");

                return false;
            }
             
            var cmd = update as BotUpdate;

            try
            {
                if (this.agent.isBusy)
                {
                    Bus.broadcast("Can't execute remote command, agent is busy");
                    return false;
                }

                if (cmd != null && this.agent!=null)
                {
                    var parms = cmd.parms;//.cloneAndMerge(this.parms);

                    //asset.history.price = 9.944m;

                    if (this.amIConcerned(cmd as BotUpdate))
                    {

                            if (cmd.type == (int)BotUpdate.TYPE.DEBUG)
                        {
                       /*     if (this.agent.has("TP") && this.agent.order("TP").isFinished == false)
                            {
                                var order = this.agent.order("TP");
                                this.agent.modify("TP", order, order.price + asset.priceresolution, null).GetAwaiter().GetResult();
                            }
                            else
                            {
                                this.agent.takeprofit(7, 1);
                                //Bus.broadcast("Couldn't find order with tag BUY to debug");
                            }
                                
                            */
                            //this.agent.buyNow("BUYAT", (decimal)parms.tradesize.First());
                        }

                        if (cmd.type == (int)BotUpdate.TYPE.OPENLONGAT && parms.price.HasValue)
                            this.agent.openAt(ExchangeOrder.SIDE.LONG, (decimal) parms.price.Value, (decimal) parms.tradesize.Value, "BUYAT", ExchangeOrder.FLAGS.EMPTY, parms.takeprofit, parms.stoploss);

                        if (cmd.type == (int)BotUpdate.TYPE.CLOSELONGAT && parms.price.HasValue)
                            this.agent.closeAt(ExchangeOrder.SIDE.LONG, (decimal)parms.price.Value, (decimal) parms.tradesize.Value, "SELLAT", ExchangeOrder.FLAGS.EMPTY, parms.takeprofit, parms.stoploss);

                        if (cmd.type == (int)BotUpdate.TYPE.OPENLONG)
                            this.agent.openNow(ExchangeOrder.SIDE.LONG, (decimal)parms.tradesize.Value, "BUYNOW", ExchangeOrder.FLAGS.EMPTY, parms.takeprofit, parms.stoploss);

                        if (cmd.type == (int)BotUpdate.TYPE.CLOSELONG)
                            this.agent.closeNow(ExchangeOrder.SIDE.LONG, (decimal?)parms.tradesize ?? this.position._long.size, "SELLNOW", ExchangeOrder.FLAGS.EMPTY, parms.takeprofit, parms.stoploss);

                        if (cmd.type == (int)BotUpdate.TYPE.OPENSHORTAT && parms.price.HasValue)
                            this.agent.openAt(ExchangeOrder.SIDE.SHORT, (decimal)parms.price.Value, (decimal)parms.tradesize.Value, "BUYAT", ExchangeOrder.FLAGS.EMPTY, parms.takeprofit, parms.stoploss);

                        if (cmd.type == (int)BotUpdate.TYPE.CLOSESHORTAT && parms.price.HasValue)
                            this.agent.closeAt(ExchangeOrder.SIDE.SHORT, (decimal)parms.price.Value, (decimal)parms.tradesize.Value, "SELLAT", ExchangeOrder.FLAGS.EMPTY, parms.takeprofit, parms.stoploss);

                        if (cmd.type == (int)BotUpdate.TYPE.OPENSHORT)
                            this.agent.openNow(ExchangeOrder.SIDE.SHORT, (decimal)parms.tradesize.Value, "BUYNOW", ExchangeOrder.FLAGS.EMPTY, parms.takeprofit, parms.stoploss);

                        if (cmd.type == (int)BotUpdate.TYPE.CLOSESHORT)
                            this.agent.closeNow(ExchangeOrder.SIDE.SHORT, (decimal?)parms.tradesize ?? this.position._short.size, "SELLNOW", ExchangeOrder.FLAGS.EMPTY, parms.takeprofit, parms.stoploss);
                        /*
                        if (cmd.type == (int)BotUpdate.TYPE.TAKEPROFIT)
                        {
                            if (parms.takeprofit.HasValue)
                                this.agent.takeprofit(parms.takeprofit.Value, this.asset.position.size, null);
                             else
                                Log.warning("REMOTABLE", "Takeprofit parm missing");
                        }

                        if (cmd.type == (int)BotUpdate.TYPE.STOPLOSS)
                        {
                            if (parms.stoploss.HasValue)
                                this.agent.stoploss(parms.stoploss.Value, this.asset.position.size, null);
                            else
                                Log.warning("REMOTABLE", "Stoploss parm missing");
                        }
                        */
                        if (cmd.type == (int)BotUpdate.TYPE.RESET)
                            this.agent.reset();
                      
                        if (cmd.type == (int)BotUpdate.TYPE.WLONG && this.agent is AtomicTradingAgent)
                            (this.agent as AtomicTradingAgent).openLong(null, parms.takeprofit, parms.stoploss, (decimal?)parms.tradesize);

                        if (cmd.type == (int)BotUpdate.TYPE.WSHORT && this.agent is AtomicTradingAgent)
                            (this.agent as AtomicTradingAgent).openShort(null, parms.takeprofit, parms.stoploss, (decimal?)parms.tradesize);

                        //                    return this.openShort(asset.price, parms.takeprofit.First(), parms.stoploss.First(), parms.tradesize.First(), parms.fastposition);
                        /*
                      if (cmd.type == (int)BotUpdate.TYPE.MSTOPLOSS) {
                          if (parms.stoploss.HasValue)
                              this.agent.movingstoploss((decimal)parms.stoploss * asset.quoteprecision, this.asset.position.size, null);
                          else
                              Log.warning("REMOTABLE", "Stoploss parm missing");
                      }
                      */
                       this.agent.execute();
                    }              
                }

            } catch (Exception e)
            {
                Log.error("BOTSTRAT", "Error during execution of command", e);
            }
            return true;
        }
         


    }
}
