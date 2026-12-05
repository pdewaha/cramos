using Dapper;
using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{/*
    public class Broker : Module
    {
        private bool IMMEDIATE_TP_SL = false;

        private SemaphoreSlim semaphore;
        private Exchange getExchangeFor(Exchange.EXCHANGE x) => this.mod<Exchanges>().getExchangeFor(x);
        public Broker(Cramos pCramos) : base(pCramos)
        {
            this.semaphore = new SemaphoreSlim(1);
        }

        async public override Task<bool> init()
        {

            this.requestPrivateDBAccessor();

            return true;
        }

        // MOST IMPORTANT DISPATCHER
        async private Task<bool> processOrderUpdate(Asset pAsset, Position pPosition, ExchangeOrder pExchangeOrder, OrderUpdate pUpdate)
        {

            Log.debug("ORDERS", "Received Order update for (" + pUpdate.id + ") with status (" + pUpdate.getState().ToString() + ") and type (" + pExchangeOrder.getType().ToString() + ") on asset (" + pAsset.symbol + ")");

            //#########################################################################################################

            if (pExchangeOrder.isGetPositionType())
            {
                // Registered
                if (pUpdate.inState(ExchangeOrder.STATE.OPEN))
                {
                    Log.debug("BROKER", "Position now confirmed and waiting for fill: " + pPosition.ToString());
                    pExchangeOrder.setState(ExchangeOrder.STATE.OPEN);
                    pPosition.setState(Position.STATE.NEW);
                }

                // Cancelled
                if (pUpdate.inState(ExchangeOrder.STATE.CLOSED) && pUpdate.price.HasValue == false)
                {
                    Log.debug("BROKER", "Position waiting for fill, canceled on (" + pAsset.symbol + "), invalid limit price maybe");

                    pPosition.setState(Position.STATE.CANCELED);
                    
                    return true;
                }

                // Sell all order, attention to order
                if (pUpdate.inState(ExchangeOrder.STATE.CLOSED) && pUpdate.price.HasValue && pPosition.inState(Position.STATE.OPEN))
                {
                    Log.debug("ORDERS", "Explicit sell on asset (" + pAsset.symbol + ")");

                    pExchangeOrder.setState(ExchangeOrder.STATE.CLOSED);

                    pPosition.adjustClosePrice(pUpdate.price.Value, pUpdate.size.Value, pUpdate.remainingsize);

                    if (pPosition.isClosed())
                    {
                        pPosition.setState(Position.STATE.CLOSED);
                    }
                    else
                        Log.info("BROKER", "Position on (" + pAsset.symbol + ") not completely closed, sold (" + pPosition.closedsize + ") vs total (" + pPosition.size + ")");

                    //this.mod<Accounting>().freeBalanceForPosition(pUpdate.size.Value * pUpdate.price.Value, pPosition.isClosed());


                    return true;
                }

                // Get Position Closed with price / Position FILL
                if (pUpdate.inState(ExchangeOrder.STATE.CLOSED) && pUpdate.price.HasValue && pPosition.inState(Position.STATE.NEW))
                {
                  //  this.mod<Accounting>().reserveBalanceForPosition(pUpdate.price.Value * pUpdate.size.Value, pPosition.isNew()).GetAwaiter().GetResult();

                    pPosition.adjustFillPrice(pUpdate.price.Value, pUpdate.size.Value, pUpdate.remainingsize);

                    Log.debug("ORDERS", "Position filled for asset (" + pAsset.symbol + ") at price ("+pUpdate.price.Value.R(4)+") with current fees ("+pPosition.getFees().R(6)+")");

                    pExchangeOrder.setState(ExchangeOrder.STATE.CLOSED);
                    pPosition.setState(Position.STATE.OPEN);

                    if (IMMEDIATE_TP_SL == false && this.spawnTriggers(pAsset, pPosition) == false)
                    {
                        resetAsset(pAsset);
                        return false;
                    }
                    
                    return true;
                }
            }


            if ((pExchangeOrder.isType(ExchangeOrder.TYPE.STOPLOSS) || pExchangeOrder.isType(ExchangeOrder.TYPE.MOVING_STOPLOSS) || pExchangeOrder.isType(ExchangeOrder.TYPE.TAKEPROFIT)) && pUpdate.inState(ExchangeOrder.STATE.CLOSED))
            {

                // SL || TP  CANCELED
                if (pUpdate.price.HasValue == false)
                {
                    //          Log.debug("BROKER", "SL || TP cancelled on ("+pAsset.symbol+")");
                    pExchangeOrder.setState(ExchangeOrder.STATE.CANCELED);
                    //     pPosition.setState(Position.STATE.CANCELED);
                }

                // SL || TP  FILLED
                if (pUpdate.price.HasValue)
                {
                    pExchangeOrder.setState(ExchangeOrder.STATE.CLOSED);

                    if (pPosition.getState() == Position.STATE.NEW)
                    {
                        Log.warning("BROKER", "Got filled on stoploss or takeprofit too quick, no fill yet");
                        return this.resetAsset(pAsset);
                    }


                    pPosition.adjustClosePrice(pUpdate.price.Value, pUpdate.size.Value, pUpdate.remainingsize);

                    if (pPosition.isClosed())                   
                        pPosition.setState(Position.STATE.CLOSED);

                    if (pExchangeOrder.isType(ExchangeOrder.TYPE.TAKEPROFIT)) 
                        Counters.get().TookProfit++;
                    else
                        Counters.get().StoppedLoss++;

                    Log.debug("BROKER", pExchangeOrder.getType() + " filled at ("+pUpdate.price.Value+")");
                    //this.mod<Accounting>().freeBalanceForPosition(pUpdate.size.Value * pUpdate.price.Value, pPosition.isClosed());

                    pAsset.position = pPosition;

          //          this.wrapPosition();
                }
            }

            return true;
        }

        public bool resetAsset(Asset pAsset)
        {

            Log.info("BROKER", "Reseting asset ("+pAsset.symbol+")");

            Counters.get().BrokerAssetReset++;

            if (pAsset.hasPosition())
            {
                //Log.info("REMOTE", "Closing position on (" + pAsset.position + ")");
                pAsset.position.state = (int)Position.STATE.CANCELED;
                this.db.upsert<Position>(pAsset.position);
                cramos.db.save(pAsset);
             
            }

            Log.info("REMOTE", "Selling all positions on (" + pAsset.symbol + ")");

            Cramos.get().mod<Exchanges>().getExchangeFor(pAsset.getExchange()).sellAllPositions(pAsset.symbol);

            this.cramos.db.execute("UPDATE position set state=@state where state!=@finish and account=@account and asset=@asset", new { finish = (int)Position.STATE.CLOSED, state = (int)Position.STATE.CANCELED, account = pAsset.getAccount(), asset = pAsset.id });

            Cramos.get().mod<Exchanges>().getExchangeFor(pAsset.getExchange()).cancelAllOrders(pAsset.symbol);

            foreach (var account in this.cramos.getAssets().getEnabled().Select(x => x.getAccount()))
                this.cancelAllExchangeOrdersFor(pAsset);

            return true;
        }

        private void cancelAllExchangeOrdersFor(Asset pAsset)
        {
            this.cramos.db.execute("UPDATE exchangeorder set state=@state where account=@account and asset=@asset and state!=@finished", new { state = (int)ExchangeOrder.STATE.CANCELED, account = pAsset.getAccount(), asset = pAsset.id, finished=(int)ExchangeOrder.STATE.CLOSED });
        }

        async public Task<bool> analyseTriggerCoherence(TradeUpdate pUpdate, Asset pAsset)
        {

            if (pAsset.position!=null && pAsset.position.getState()!=Position.STATE.NEW && pAsset.position.getState() != Position.STATE.OPEN)
                return true;

            /*
            if (pAsset.position.takeprofitprice == pUpdate.trade.price)
            {

            }

            if (pAsset.position.stoplossprice == pUpdate.trade.price)
            {

            }
            *//*
            return true;
        }
        
        public override bool receiveUpdate(Update pUpdate)
        {

            if (base.receiveUpdate(pUpdate) == false)
                return false;

            if (pUpdate is AssetTypeUpdate == false)
                return false;

            var update = pUpdate as OrderUpdate;

            var asset = this.cramos.getAsset((pUpdate as AssetTypeUpdate).asset);

            if (asset == null || asset.getAccount() != (pUpdate as AssetTypeUpdate).account)
                return false;

            if (pUpdate is TradeUpdate)
                return this.analyseTriggerCoherence(pUpdate as TradeUpdate, asset).GetAwaiter().GetResult();

            if (pUpdate is OrderUpdate == false)
                return false;

            using (crono.start("BrokerReceiveUpdate"))
            {
                try
                {
                    semaphore.Wait();
                    Position position;

                    this.db.upsert<OrderUpdate>(update);                    

                    position = this.db.getPosition(this.cramos.getAssets().get(update.asset));

                    if (position == null)
                    {
                        Log.warning("BROKER", "Broker got exchange notification about (" + update.asset + ") which has no position");
                        return false;
                    }

                    if (position.runid != this.cramos.getRunID())
                    {
                        Log.debug("BROKER", "Ignoring orderupdate, not authorative to this position");
                        return true;
                    }

                    ExchangeOrder exchangeOrder;
                    Position.STATE originalState;

                    exchangeOrder = this.db.getOrderByRid(pUpdate as OrderUpdate, asset.id, position);
                    originalState = (Position.STATE)position.state;

                 //   Log.debug("UPDATES", "Received order update for (" + asset.symbol + ") of type (" + exchangeOrder.getType()+ ")");

                    /*   if (exchangeOrder != null)
                           exchangeOrder.setState(update.getState());*/

                    // manual close
                    if (position != null && asset != null && exchangeOrder == null && update.inState(ExchangeOrder.STATE.CLOSED) && update.price.HasValue) // price==null is cancel of order
                    {

                        Log.debug("BROKER", "Received manual close on position");

                        position.adjustClosePrice(update.price.Value, update.size.Value, update.remainingsize);

                         if (position.isClosed())
                            this.wrapPosition(asset, position, Position.STATE.CANCELED).GetAwaiter().GetResult(); 
                        else
                            this.db.upsert<Position>(position);

                       // this.mod<Accounting>().freeBalanceForPosition(update.size.Value * update.price.Value, position.isClosed());

                        return true;
                    }


                    if (position == null || exchangeOrder == null)
                    {
                        Log.debug("BROKER", "Couldn't find data to order (" + Utils.Unpack(update.asset) + ")");
                        this.resetAsset(asset);
                        return false;
                    }

                    this.processOrderUpdate(asset, position, exchangeOrder, update).GetAwaiter().GetResult();

                    this.db.upsert<ExchangeOrder>(exchangeOrder);

                    //Log.debug("BROKER", "Treatet position on (" + asset.symbol + ") from originalstate ("+originalState+") to ("+position.getState()+")");

                    if (position.inState(originalState) == false && position.isFinished())
                        this.wrapPosition(asset, position, position.getState()).GetAwaiter().GetResult();
                    else
                        this.notifyAboutPosition(asset, update.datetime, position);

                }
                catch (Exception e)
                {
                    Log.error("BROKER", "Exception in receiveUpdate with (" + e.Message + ")", e);
                }
                finally
                {
                    semaphore.Release();
                }
            }

            return true;
        }
        public virtual bool openPosition(Asset pAsset, Position pPosition)
        {
            semaphore.Wait();

            try
            {
                if (this.hasAssetPosition(pAsset))
                {
                    Log.info("POSITION", "Open position ignored, due to open position on ("+pAsset.symbol+")");
                    return false;
                }

                Log.debug("POSITION", "Opening position, in mode ("+pPosition.getOpenType()+"): " + pPosition.ToString());

                pPosition.state = (int)Position.STATE.NEW;
                pPosition.created = Cramos.Now();
                pPosition.updated = Cramos.Now();
                pPosition.asset = pAsset.id;

                if (this.cramos.db.upsert<Position>(pPosition) == false)
                    return false;

                var exchg = this.getExchangeFor(pAsset.getExchange());
                if (exchg == null)
                    return false;

                Counters.get().PositionsOpened++;

                if (this.commitPosition(pAsset, pPosition, IMMEDIATE_TP_SL))
                {
                    this.notifyAboutPosition(pAsset, Cramos.Now(), /*Position.STATE.OPEN,*/ pPosition);
                    Log.debug("BROKER", "Position committed ("+pPosition.ToString()+")");
                }

                //this.wrapPosition(pAsset, pPosition, Position.STATE.CANCELED).GetAwaiter().GetResult();

                return pPosition.isFinished() == false;
            }
            catch (Exception e)
            {
                Log.error("BROKER", "Exception in openPosition with (" + e.Message + ")", e);
            }
            finally
            {
                semaphore.Release();
            }

            return false;
        }

        private List<Task<ExchangeOrder>> placeTriggers(Asset pAsset, Position pPosition)
        {
            var openProfitTrigger   = this.placeOrder(pAsset, (Position.DIRECTION)pPosition.direction, ExchangeOrder.TYPE.TAKEPROFIT, pPosition.getTakeProfitPrice((decimal)pAsset.price), null, pPosition.size.Value, pPosition.id);
            var openLossTrigger     = this.placeOrder(pAsset, (Position.DIRECTION)pPosition.direction, pPosition.mstop.HasValue ? ExchangeOrder.TYPE.MOVING_STOPLOSS : ExchangeOrder.TYPE.STOPLOSS, pPosition.getStopLossPrice((decimal)pAsset.price), pPosition.mstop, pPosition.size.Value, pPosition.id);

            return new List<Task<ExchangeOrder>> { openProfitTrigger, openLossTrigger };
        }

        private bool spawnTriggers(Asset pAsset, Position pPosition)
        {
            var set = this.placeTriggers(pAsset, pPosition);
            Task.WaitAll(set.ToArray());

            if (set[0].GetAwaiter().GetResult() == null || set[1].GetAwaiter().GetResult() == null)
            {
                Log.error("BROKER", "TakeProfit order or Stoploss not accepted (" + pAsset.symbol + ")");
                return false;
            }

            return true;
        }

        private bool commitPosition(Asset pAsset, Position pPosition, bool pParallel)
        {
            var defunc = false;
            var openPositionTask = this.placeOrder(pAsset, (Position.DIRECTION)pPosition.direction, pPosition.getOpenType(), pPosition.price.Value, null, pPosition.size.Value, pPosition.id);
            var set = new List<Task<ExchangeOrder>> { openPositionTask };

            if (pParallel)            
                set.AddRange(this.placeTriggers(pAsset, pPosition));
                       
            Task.WaitAll(set.ToArray());

            var openPositionOrder = openPositionTask.GetAwaiter().GetResult();

            if (openPositionOrder == null)
            {
                Log.debug("BROKER", "Position open order couldn't execute (" + pAsset.symbol + ")");
                defunc = true;
            } else
                pPosition.size = openPositionOrder.size;

            if (pParallel && (set[1].GetAwaiter().GetResult() == null || set[2].GetAwaiter().GetResult()==null))
            {
                Log.debug("BROKER", "TakeProfit order or Stoploss not accepted (" + pAsset.symbol + ")");
                defunc = true;
            }
            
            if (defunc) { 
                resetAsset(pAsset);
                return false;
            }

            return true;
        }*/
        /*
        private bool commitPositionParallel(Asset pAsset, Position pPosition)
        {
            var openProfitTrigger = this.placeOrder(pAsset, (Position.DIRECTION)pPosition.direction, ExchangeOrder.TYPE.TAKEPROFIT, pPosition.takeprofitprice, null,  pPosition.size.Value, pPosition.id);
            var openLossTrigger = this.placeOrder(pAsset, (Position.DIRECTION)pPosition.direction, pPosition.trailingstop.HasValue ? ExchangeOrder.TYPE.MOVING_STOPLOSS : ExchangeOrder.TYPE.STOPLOSS, pPosition.stoplossprice, pPosition.trailingstop, pPosition.size.Value, pPosition.id);
            var openPositionTask = this.placeOrder(pAsset, (Position.DIRECTION)pPosition.direction, pPosition.getOpenType(), pPosition.price.Value, null, pPosition.size.Value, pPosition.id);

            var set = new Task<ExchangeOrder>[] { openPositionTask, openProfitTrigger, openLossTrigger };

            Task.WaitAll(set);

            var openPositionOrder = openPositionTask.GetAwaiter().GetResult();
            var openProfitOrder = openProfitTrigger.GetAwaiter().GetResult();
            var openLossOrder = openLossTrigger.GetAwaiter().GetResult();

            if (openPositionOrder == null || openProfitOrder==null || openLossTrigger==null)
            {
                if (openPositionOrder==null)
                {
                    Log.debug("BROKER", "Position open order couldn't execute ("+pAsset.symbol+")");
                }

                if (openProfitOrder==null)
                {
                    Log.debug("BROKER", "TakeProfit order not accepted (" + pAsset.symbol + ")");
                }

                if (openLossOrder==null)
                {
                    Log.debug("BROKER", "Stoploss order not accepted (" + pAsset.symbol + ")");
                }

                resetAsset(pAsset);

                return false;
            }

            pPosition.size = openPositionOrder.size;
            
            return true;
        }
        *//*

        private bool hasAssetPosition(Asset pAsset)
        {
            var position = this.db.getPosition(pAsset);

            return position != null && position.isFinished() == false;
        }

        async public Task<ExchangeOrder> placeOrder(Asset pAsset, Position.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal? pMovingStop, decimal pSize, long? pPositionID)
        {
            try
            {
                var exchg = this.getExchangeFor(pAsset.getExchange());
                if (exchg == null)
                    return null;

                var order = await exchg.placeOrderFor(pAsset, pDirection, pType, pPrice, pSize, pMovingStop);
                if (order == null)
                    return null;

                order.pid = pPositionID;

                this.cramos.db.upsert<ExchangeOrder>(order);

                return order;
            }
            catch (Exception e)
            {
                Log.error("BROKER", "Exception in placeOrder with (" + e.Message + ")", e);
            }

            return null;
        }

        async private Task<bool> wrapPosition(Asset pAsset, Position pPos, Position.STATE pConclusion = Position.STATE.CLOSED)
        {
            Log.debug("BROKER", "Wrapping position on (" + pAsset.symbol + ") with conclusion (" + pConclusion + ")");

            var orderconclusion = pConclusion == Position.STATE.CLOSED ? ExchangeOrder.STATE.CLOSED : ExchangeOrder.STATE.CANCELED;

            if (pPos.finished.HasValue == false)
                pPos.finished = Cramos.Now();

            pPos.state = (int)pConclusion;
            this.db.upsert<Position>(pPos);

            this.notifyAboutPosition(pAsset, Cramos.Now(), pPos);
          
            var exchg = this.getExchangeFor(pAsset.getExchange());
            if (exchg != null)
            {
                this.cancelAllExchangeOrdersFor(pAsset);
                await exchg.cancelAllOrders(pAsset.symbol);
            }

            if (exchg is SimulatedExchange)
            {
                Log.debug("BROKER", "After clean, on wrap, we have ("+(exchg as SimulatedExchange).orders.Count()+") orders in sim exchange");
            }

            Log.debug("BROKER", "("+pAsset.symbol+") wrapped ###############################################");

            return true; // this.resetAsset(pAsset);
        }

        async public Task<bool> sellPosition(Position pPosition)
        {
            var asset = this.cramos.getAsset(pPosition.asset);
            if (asset == null)
                return false;

            //return (await this.sellPosition(asset, pPosition.getDirection() == Position.DIRECTION.LONG ? Position.DIRECTION.SHORT : Position.DIRECTION.LONG, ExchangeOrder.TYPE.MARKET, pPosition.price.Value, pPosition.size.Value, pPosition.id)) != null;

            return (await this.placeOrder(asset, pPosition.getDirection()==Position.DIRECTION.LONG ? Position.DIRECTION.SHORT : Position.DIRECTION.LONG, ExchangeOrder.TYPE.MARKET, pPosition.price.Value, pPosition.mstop, pPosition.size.Value, pPosition.id)) != null;
        }

        public void closeAllOrders()
        {
            foreach (var xchg in this.mod<Exchanges>().getExchanges().Values)
                xchg.cancelAllOrders();
        }

        public void notifyAboutPosition(Asset pAsset, DateTimeOffset pTS,/* Position.STATE pOriginalState,*/ Position pPosition)
        {
            Log.debug("ORDERS", "Synchronously spooling position update for (" + pAsset.symbol + ") with new state (" + pPosition.getState().ToString() + ")");
            pPosition.updated = Cramos.Now();
            this.db.upsert<Position>(pPosition);
            pAsset.setPosition(pPosition);

            var update = new PositionUpdate(pTS, pAsset.id/*, (int)pOriginalState*/, (int)pPosition.state, pPosition.id, pPosition.getCost(), pPosition.getPNL(), pPosition.account);

            Bus.notifySynchronized(update);
        }

    }*/
}
