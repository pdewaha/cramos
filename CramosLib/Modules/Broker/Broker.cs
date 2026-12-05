using Cramos.Framework.Modules.Broker;
using CryptoExchange.Net;
using CryptoExchange.Net.Objects;
using Microsoft.VisualBasic;
using System.Collections.Concurrent;

namespace Cramos
{
    public class Broker : Module, IDataReceivable
    {
        public EXU.TYPE feeds => EXU.TYPE.TRADE;
    
        private long idCounter = 1;
        private ConcurrentDictionary<long, BrokerSync> syncs;
        private OrderTracker tracker;

        private ExchangeClient getExchangeFor(ExchangeClient.EXCHANGE x) => this.mod<Exchanges>().getExchangeFor(x);

        public Broker(Cramos pCramos) : base(pCramos)
        {
            this.syncs = new ConcurrentDictionary<long, BrokerSync>();
            this.tracker = new OrderTracker();
        }

        async public override Task<bool> init()
        {
            this.requestPrivateDBAccessor();

            return true;
        }

        public bool hasOpenOrders(Asset pAsset) => this.tracker.hasOpenOrders(pAsset);


        public void setSync(bool pEnabled)
        {
            if (pEnabled)
                this.cramos.mod<Cron>().add(Settings.ORDER_SYNC_INTERVAL, async () => { await synch(); }, "BrokerSynch");
            else
                this.cramos.mod<Cron>().remove("BrokerSynch");
        }

        async public Task synch() 
        {
            return;
            /*
            var orders = new List<ExchangeOrder>();

            var xchgs = this.mod<Exchanges>().getExchanges().Values;

            foreach (var xchg in xchgs)                           
                orders.AddRange(await xchg.getOpenOrders());
            
//            Log.debug("BROKER", "Broker found ("+orders.Count()+") total orders on (" + xchgs.Count() + ") exchanges");

            Bus.notifyLocal(new OrdersSynchUpdate(orders));
            */
        }

        public BrokerSync getSynchFor(long pAssetID)
        {
            if (this.syncs.ContainsKey(pAssetID) == false)
                this.syncs.TryAdd(pAssetID, new BrokerSync(pAssetID));
            
            return this.syncs[pAssetID];
        }
        /*
        async public Task<ExchangeOrder> modifyOrder(ExchangeOrder pExchangeOrder, decimal? pLimitOrTrailing, decimal? pSize)
        {
            var exchg = this.cramos.mod<Exchanges>().getExchangeFor(this.cramos.getAsset(pExchangeOrder.asset).getExchange());
            if (exchg == null)
                return null;

            return await exchg.modifyOrder(pExchangeOrder, pLimitOrTrailing, this.roundSize(this.cramos.getAsset(pExchangeOrder.asset), pSize));
        }*/

        

        async public Task<bool> placeOrder(Asset pAsset, ExchangeOrder.SIDE pSide, ExchangeOrder.DIRECTION pDirection, ExchangeOrder.TYPE pType, decimal? pPrice, decimal? pMovingStop, decimal pSize, ExchangeOrder.FLAGS pOptions = ExchangeOrder.FLAGS.EMPTY, decimal? pTP = null, decimal? pSL = null)
        {             

            if (pPrice.HasValue && pAsset.validatePrice(pPrice.Value) == false)
            {
                Log.breach("Price (" + pPrice.Value + ") couldn't be validated for asset (" + pAsset.getFQSymbol() + ") having price resolution ("+pAsset.quoteprecision+")");
                return false;
            }

            if (pAsset.validateSize(pSize) == false)
            {
                Log.breach("Tradesize (" + pSize + ") couldn't be validated for asset (" + pAsset.getFQSymbol() + ") having size resolution (" + pAsset.baseprecision + ")");
                return false;
            }

            if (pTP.HasValue && pAsset.validatePrice(pTP.Value) == false)
            {
                Log.breach("Takeprofit (" + pTP.Value + ") couldn't be validated for asset (" + pAsset.getFQSymbol() + ") having price resolution (" + pAsset.quoteprecision + ")");
                return false;
            }

            if (pSL.HasValue && pAsset.validatePrice(pSL.Value) == false)
            {
                Log.breach("Stoploss (" + pSL.Value + ") couldn't be validated for asset (" + pAsset.getFQSymbol() + ") having price resolution (" + pAsset.quoteprecision + ")");
                return false;
            }

            try
            {
                this.getSynchFor(pAsset.id).waitSemaphore("PLACEORDER");

                var size = this.roundSize(pAsset, pSize);

                var exchg = this.getExchangeFor(pAsset.getExchange());
                if (exchg == null)
                {
                    Log.breach("Couldn't get exchange for asset (" + pAsset.getFQSymbol() + ")");
                    return false;
                }

                var reservedID = "PO_"+Utils.getLongUniqueID();

                this.tracker.expect(pAsset.id, reservedID);

                var res = await exchg.placeOrderFor(pAsset, pSide, pDirection, pType, pPrice, size.Value, pMovingStop, pOptions, pTP, pSL, reservedID);
                if (res==false)
                {
                    this.tracker.unexpect(pAsset.id, reservedID);
                    return false;
                }
                    

#if !RELEASE
                Log.client("###### C>>>>>>>EX> Order placed ########");
#endif
                //this.cramos.db.upsert<ExchangeOrder>(order);

                return res;
            }
            catch (Exception e)
            {
                Log.error("BROKER", "Exception in placeOrder with (" + e.Message + ")", e);
            }
            finally
            {
                //Log.console("FREED Semaphore");
                this.getSynchFor(pAsset.id).releaseSemaphore("PLACEORDER");
            }

            return false;
        }


        protected Decimal? roundSize(Asset pAsset, Decimal? pSize)
        {
            if (pSize.HasValue == false)
                return null;

            if (pSize > 0)
                return Math.Max(pAsset.baseprecision, Math.Abs(Math.Floor(pSize.Value / (Decimal)pAsset.baseprecision) * (Decimal)pAsset.baseprecision));

            if (pSize < 0)
                return -Math.Max(pAsset.baseprecision, Math.Abs(Math.Ceiling(pSize.Value / (Decimal)pAsset.baseprecision) * (Decimal)pAsset.baseprecision));

            return pSize;
        }

        public virtual void receiveData(Asset pAsset, EXU pUpdate)
        {

          /*  if (pExu.type==EXU.TYPE.TRADE)
                pAsset.position.maxdrawdown = Math.Min(pAsset.position.maxdrawdown, pAsset.position.getUnrealised((Decimal)pExu.price));
          */

        }

        public bool hasOrders(Asset pAsset) => this.tracker.hasOpenOrders(pAsset);

        public override bool receiveUpdate(iUpdate pUpdate)
        {
            using (crono.start("BrokerUpdateReception"))
            {
                if (pUpdate is AssetTypeUpdate == false)
                    return false;

                var asset = this.cramos.getAsset(pUpdate.asset.Value);
 
                if (pUpdate is OrderUpdate == false)
                    return true;

                var update = pUpdate as OrderUpdate;

                try
                {

                    this.getSynchFor(asset.id).waitSemaphore("UPDATE");

                    this.tracker.synchOrdersWith(update);

                    if (update.state != ExchangeOrder.STATE.PARTIALLYFILLED && update.state != ExchangeOrder.STATE.FILLED)
                        return true;
                     
#if !RELEASE

                    Log.client("###### EX>>>>>>>C> Order update [" + update.id + "] @ state (" + update.state + ") with reduction (" + update.order.isReducing() + ")");
#endif

                    PNLUpdate pnlUpdate = null;

                    if (update.order.isReducing())
                    {
                        Log.client("Received reducing orderupdate for pnl calculation: ("+update.rid+") "+update.ToString());
                        pnlUpdate = this.triggerPNL(asset, update);
                        Bus.notifyLocal(pnlUpdate, true, false);
                    }

                    asset.position.getPositionForSide(update.side).adjustPositions(update);
                    

                    var bUpdate = new BrokerUpdate(asset, update.order, update.averageprice, update.filledsize ?? 0, update.remainingsize, update.account, pnlUpdate != null ? pnlUpdate.pnl : null) { id = idCounter++ };

                    bUpdate.datetime = Cramos.Now();

                    Bus.notifyLocal(bUpdate, true, false);

                }
                catch (Exception e)
                {
                    Log.error("BROKER", "Error during reception of orderupdate (" + e.Message + ")");
                }
                finally
                {
                    this.getSynchFor(asset.id).releaseSemaphore("UPDATE");                   

                }

            }
            return true;
        }
    

        public PNLUpdate triggerPNL(Asset pAsset, OrderUpdate pUpdate)
        {

//            Log.console("TriggerPNL based on  ("+pUpdate.rid+") " + pUpdate.ToString());

            var positionSide = pAsset.position.getPositionForSide(pUpdate.side);
            var filledSize = pUpdate.filledsize;
            var avgPrice = pUpdate.averageprice;
            var sideModul = pUpdate.side == ExchangeOrder.SIDE.LONG ? 1m : -1m;


            try
            {
                Log.client("Calculating pnl on (" + pAsset.fqsymbol + ")");

                
                var pnl = new PNL(this.cramos.getRunID(), pAsset)
                {
                    created = Cramos.Now(),
                    side = (int)pUpdate.side,
                    size = filledSize.Value,
                    price = avgPrice.Value,
                    leverage = this.mod<Accounting>().getAccountFor(pAsset).leverage,
                    fees = (positionSide.fees * (filledSize.Value / positionSide.size)) + pUpdate.fees,
                    pnl = (avgPrice.Value - positionSide.price) * sideModul,
                    unrealized = positionSide.getUnrealised(pAsset.price),
                    wrapup = positionSide.size == 0,
                    maxcost = positionSide.getCost(),
                    maxdrawdown = positionSide.maxdrawdown,
                };

                this.db.insert<PNL>(pnl);

                return new PNLUpdate(pUpdate.datetime, pAsset.id, pAsset.position, pnl, pnl.account);

            } catch (Exception e)
            {
                Log.error("BROKER", "Error during PNL calculation ("+e.Message+")", e);
            }
            //    this.logPosition(pAsset, true, pnl);


            return null;
        }
       
        public void triggerUnrealizedPNL(Asset pAsset)
        {
            Log.debug("BROKER", "Calculating unrealized pnl on (" + pAsset.fqsymbol + ")");

            foreach (var pside in  new HedgedPosition[] { pAsset.position.getPositionForSide(ExchangeOrder.SIDE.LONG) , pAsset.position.getPositionForSide(ExchangeOrder.SIDE.SHORT) })
            {
                if (pside.size == 0)
                    continue;

                var pnl = new PNL(this.cramos.getRunID(), pAsset)
                {
                    created = Cramos.Now(),
                    side = (int)pside.side,
                    size = 0,
                    price = 0,
                    leverage = this.mod<Accounting>().getAccountFor(pAsset).leverage,
                    fees = 0,
                    pnl = 0,
                    unrealized = pside.getUnrealised(pAsset.price),
                    wrapup = pside.size == 0,
                    maxcost = pside.getCost(),
                };

                this.db.insert<PNL>(pnl);

                var pnlUpdate = new PNLUpdate(Cramos.Now(), pAsset.id, pAsset.position, pnl, cramos.getAccount());
                Bus.notifyLocal(pnlUpdate, true, false);

                //new PNLUpdate(Cramos.Now(), pAsset.id, pAsset.position, pnl,.account)
            }
           
            return ;
        }
      

        async public Task<bool> setLeverage(decimal pLeverage)
        {
            foreach (var account in this.cramos.mod<Accounting>().getAccounts()) {
                if (pLeverage < 1m || account.maxleverage < pLeverage)
                    throw new Fail("Invalid leverage");

                account.leverage = pLeverage;
            }

            foreach (var item in this.cramos.mod<Exchanges>().getExchanges())
                if (await item.Value.setLeverage((double)pLeverage) == false)
                {
                    //
                }             

            return await this.cramos.mod<Accounting>().Synchronize();
        }

        /*
        public PNLUpdate sliceRecalcuation(Asset pAsset, OrderUpdate pUpdate, ExchangeOrder pPrevious)
        {
            PNLUpdate pnlUpdate = null;

            //var deltaFillSize = Math.Abs(Math.Abs(pUpdate.filledsize ?? 0) - Math.Abs(pPrevious.size ?? 0));
            var deltaFillSize = pUpdate.filledsize.Value;


            var isCrossOver =        pAsset.position.size != 0 &&
                                    (pAsset.position.isLong && pUpdate.isShort && Math.Abs(pAsset.position.size) < Math.Abs(deltaFillSize)
                                ||   pAsset.position.isShort && pUpdate.isLong && Math.Abs(pAsset.position.size) < Math.Abs(deltaFillSize));

            if (isCrossOver)
            {
                Log.info("BROKER", "Splitting operation to wrap position, and change side");
                var posSize = Math.Abs(pAsset.position.size);
                pnlUpdate = this.recalculatePosition(pAsset, pUpdate, posSize);
                pnlUpdate = this.recalculatePosition(pAsset, pUpdate, Math.Abs(deltaFillSize) - posSize);

            }
            else
                pnlUpdate = this.recalculatePosition(pAsset, pUpdate, deltaFillSize);


            if (pUpdate.tp.HasValue)
                pAsset.position.TP = pUpdate.tp;

            if (pUpdate.sl.HasValue)
                pAsset.position.SL = pUpdate.sl;

            return pnlUpdate;
        }*/
        /*
        private PNLUpdate recalculatePosition(Asset pAsset, OrderUpdate pUpdate, decimal pSize)
        {
            var newSize = Math.Abs(pSize);
            var signedSize = (pUpdate.isLong ? 1m : -1m) * newSize;
            var position = pAsset.position;
           // var deltaSize = newSize - position.size;
            //var newPrice = pUpdate.averageprice ?? 0m;
            var newPrice = pUpdate.price ?? 0m;
            var currSize = position.size;
            var currPrice = position.entryprice;
            var isLong = position.isLong;

            position.buysize += pUpdate.isLong ? newSize : 0m;
            position.sellsize += !pUpdate.isLong ? newSize : 0m;
            position.size += signedSize;


            var isReduce = Math.Abs(currSize + signedSize) < Math.Abs(currSize);
            var leverage = this.mod<Accounting>().getAccountFor(pAsset).leverage;
            var wrapup = position.size == 0;
            var feePolicy = (pUpdate.getType() == ExchangeOrder.TYPE.MARKET ? this.mod<Accounting>().getTakerFeeForAsset(pAsset.id) : this.mod<Accounting>().getMakerFeeForAsset(pAsset.id));
            var fees = newPrice * newSize * feePolicy;

            position.fees += fees;

            if (isReduce == false)
            {
//                var cost = newPrice * newSize / leverage;
                //position.cost += cost;                
                position.entryprice = ((currPrice * currSize) + (newPrice * signedSize)) / (currSize + signedSize);
                position.maxcost = Math.Max(position.maxcost, Math.Abs(position.entryprice * position.size)) / leverage;

                //Log.info("BROKER", "Broker updated position: " + position.ToString());
                this.logPosition(pAsset, false, null);

                return null;
            }

            var pnl = new PNL(this.cramos.getRunID(), pAsset)
            {
                created = pUpdate.datetime,
                direction = (int)(isLong ? ExchangeOrder.DIRECTION.LONG : ExchangeOrder.DIRECTION.SHORT),
                size = newSize,
                maxdrawdown = position.maxdrawdown,
                wrapup = wrapup,
                price = newPrice,
                leverage = leverage,
                maxcost = position.maxcost,
                fees = 0,
                pnl = (isLong ? 1m : -1m) * (newPrice - currPrice) * Math.Abs(newSize),
                unrealized = position.getUnrealised(pAsset.price)
            };

            if (wrapup)
            {
                //  pnl.cost = position.cost;
                pnl.fees = position.fees;
                position.fees = 0;
                //  position.cost = 0;
                position.buysize = 0;
                position.maxdrawdown = 0;
                position.sellsize = 0;
                position.maxcost = 0;
                position.entryprice = 0;
            }

            this.db.insert<PNL>(pnl);

            //Log.info("POSITION", "Position  (" + pAsset.fqsymbol + ")  updated to (" + currSize + ") to (" + position.size + ") with realised Pnl: " + pnl.ToString());
            this.logPosition(pAsset, true, pnl);

            return new PNLUpdate(pUpdate.datetime, pAsset.id, pAsset.position, pnl, pUpdate.account);
        }

        */
        /*
        private void logPosition(Asset pAsset, bool pReduced, PNL pPnl)
        {

            return;



            var p = pAsset.position;
            var d = (pReduced ? "▼" : "▲");
            var dp = "";


            if (pPnl != null && pPnl.size == 0)
                d = " ";

            /* todo
            if (pAsset.history.trades[0] != null && pAsset.history.trades[1] != null)
            {
                if (pAsset.history.trades[0].price != pAsset.history.trades[1].price)
                {
                    if (pAsset.history.trades[0].price > pAsset.history.trades[1].price)
                        dp = "▲ ";
                    else
                        dp = "▼ ";

                }
            }*//*

            var type = (p.isLong ? "LONG" : "SHORT");

            if (pAsset.position.size == 0)
                type = "";

            type = type.PadRight(10);

            var message = pAsset.history.last.datetime.ToString("dd/MM HH:mm").PadRight(14) + pAsset.symbol.PadRight(10) + ("(" + dp + "$" + pAsset.price.R(2) + ")").PadRight(12) + (type) + d + " " + (p.size.R(2).PadLeft(3) + " units").PadRight(14) + ("$" + p.entryprice.R(2)).PadLeft(6) + " entry".PadRight(12);

            if (pPnl != null)
            {
                message += ("$" + pPnl.pnl.R(2)).PadLeft(8) + " pnl".PadRight(6);
                if (pPnl.unrealized != 0m)
                    message += pPnl.unrealized.R(4) + " unrealized";
            }


            Log.console(message);
        }

        */

        async public Task<bool> resetAsset(Asset pAsset)
        {

#if !RELEASE
            Log.debug("BROKER", "Resetting asset (" + pAsset.fqsymbol + ")");
#endif
            Counters.get().BrokerAssetReset++;

            //    Task.Delay(500);
            await this.cancelOrdersFor(pAsset);
            await this.sellAllPositions(pAsset);

            //await Task.Run(() => { Task.WaitAll(); });

            pAsset.position = new Position(pAsset);

            return true;
        }


        async public Task<bool> sellAllPositions(Asset pAsset)
        {
#if !RELEASE
            Log.debug("BROKER", "Selling all positions on (" + pAsset.fqsymbol + ")");
#endif
            await Cramos.get().mod<Exchanges>().getExchangeFor(pAsset.getExchange()).sellAllPositions(pAsset.symbol);
            //this.cramos.db.execute("UPDATE position set state=@state where state!=@finish and account=@account and asset=@asset", new { finish = (int)Position.STATE.CLOSED, state = (int)Position.STATE.CANCELED, account = pAsset.getAccount(), asset = pAsset.id });

            return true;
        }

        async public Task<bool> cancelOrdersFor(Asset pAsset)
        {
#if !RELEASE
            Log.debug("BROKER", "Canceling all orders on (" + pAsset.fqsymbol + ")");
#endif
            await this.cramos.mod<Exchanges>().getExchangeFor(pAsset.getExchange()).cancelAllOrders(pAsset.symbol);
            /*
            if (this.cramos.db is SimulatedDB == false)
                this.cramos.db.execute("UPDATE exchangeorder set state=@state where account=@account and asset=@asset and state!=@finished", new { state = (int)ExchangeOrder.STATE.CANCELED, account = cramos.getAccount(), asset = pAsset.id, finished = (int)ExchangeOrder.STATE.CLOSED });
            */
            this.tracker.resetFor(pAsset);
            return true;
        }

        async public Task<bool> cancelOrder(Asset pAsset, Guid pRID)
        {
#if !RELEASE
            Log.debug("BROKER", "Cancelling pending order (" + pRID + ")");
#endif
            await this.cramos.mod<Exchanges>().getExchangeFor(pAsset.getExchange()).cancelOrder(pAsset.symbol, pRID);
            /*
            if (this.cramos.db is SimulatedDB == false)
                this.cramos.db.execute("UPDATE exchangeorder set state=@state where account=@account and asset=@asset and state!=@finished and rid=@rid", new { state = (int)ExchangeOrder.STATE.CANCELED, account = cramos.getAccount(), asset = pAsset.id, finished = (int)ExchangeOrder.STATE.CLOSED, rid = pRID });
            */
            return true;
        }
         
         
        // ##########################################################################













        /*




        // MOST IMPORTANT DISPATCHER
        async private Task<bool> processOrderUpdate(Asset pAsset, Position pPosition, ExchangeOrder pExchangeOrder, OrderUpdate pUpdate)
        {

            Log.debug("ORDERS", "Received Order update for (" + pUpdate.id + ") with status (" + pUpdate.getState().ToString() + ") and type (" + pExchangeOrder.getType().ToString() + ") on asset (" + pAsset.fqsymbol + ")");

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
                    Log.debug("BROKER", "Position waiting for fill, canceled on (" + pAsset.fqsymbol + "), invalid limit price maybe");

                    pPosition.setState(Position.STATE.CANCELED);
                    
                    return true;
                }

                // Sell all order, attention to order
                if (pUpdate.inState(ExchangeOrder.STATE.CLOSED) && pUpdate.price.HasValue && pPosition.inState(Position.STATE.OPEN))
                {
                    Log.debug("ORDERS", "Explicit sell on asset (" + pAsset.fqsymbol + ")");

                    pExchangeOrder.setState(ExchangeOrder.STATE.CLOSED);

                    pPosition.adjustClosePrice(pUpdate.price.Value, pUpdate.size.Value, pUpdate.remainingsize);

                    if (pPosition.isClosed())
                    {
                        pPosition.setState(Position.STATE.CLOSED);
                    }
                    else
                        Log.info("BROKER", "Position on (" + pAsset.fqsymbol + ") not completely closed, sold (" + pPosition.closedsize + ") vs total (" + pPosition.size + ")");

                    //this.mod<Accounting>().freeBalanceForPosition(pUpdate.size.Value * pUpdate.price.Value, pPosition.isClosed());


                    return true;
                }

                // Get Position Closed with price / Position FILL
                if (pUpdate.inState(ExchangeOrder.STATE.CLOSED) && pUpdate.price.HasValue && pPosition.inState(Position.STATE.NEW))
                {
                  //  this.mod<Accounting>().reserveBalanceForPosition(pUpdate.price.Value * pUpdate.size.Value, pPosition.isNew()).GetAwaiter().GetResult();

                    pPosition.adjustFillPrice(pUpdate.price.Value, pUpdate.size.Value, pUpdate.remainingsize);

                    Log.debug("ORDERS", "Position filled for asset (" + pAsset.fqsymbol + ") at price ("+pUpdate.price.Value.R(4)+") with current fees ("+pPosition.getFees().R(6)+")");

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

         
        public override bool receiveUpdate(iUpdate pUpdate)
        {

            if (base.receiveUpdate(pUpdate) == false)
                return false;

            if (pUpdate is OrderUpdate == false)
                return false;

            var update = pUpdate as OrderUpdate;

            var asset = this.cramos.getAsset(update.asset);

            if (asset == null || asset.getAccount() != update.account)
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

                 //   Log.debug("UPDATES", "Received order update for (" + asset.fqsymbol + ") of type (" + exchangeOrder.getType()+ ")");

                    /*   if (exchangeOrder != null)
                           exchangeOrder.setState(update.getState());*/
        /*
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

                    //Log.debug("BROKER", "Treatet position on (" + asset.fqsymbol + ") from originalstate ("+originalState+") to ("+position.getState()+")");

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
                    this.notifyAboutPosition(pAsset, Cramos.Now(), /*Position.STATE.OPEN,*//* pPosition);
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
                Log.debug("BROKER", "Position open order couldn't execute (" + pAsset.fqsymbol + ")");
                defunc = true;
            } else
                pPosition.size = openPositionOrder.size;

            if (pParallel && (set[1].GetAwaiter().GetResult() == null || set[2].GetAwaiter().GetResult()==null))
            {
                Log.debug("BROKER", "TakeProfit order or Stoploss not accepted (" + pAsset.fqsymbol + ")");
                defunc = true;
            }
            
            if (defunc) { 
                resetAsset(pAsset);
                return false;
            }

            return true;
        }
              

        async private Task<bool> wrapPosition(Asset pAsset, Position pPos, Position.STATE pConclusion = Position.STATE.CLOSED)
        {
            Log.debug("BROKER", "Wrapping position on (" + pAsset.fqsymbol + ") with conclusion (" + pConclusion + ")");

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

        public void notifyAboutPosition(Asset pAsset, DateTimeOffset pTS,/* Position.STATE pOriginalState,*/ /*Position pPosition)
        {
            Log.debug("ORDERS", "Synchronously spooling position update for (" + pAsset.fqsymbol + ") with new state (" + pPosition.getState().ToString() + ")");
            pPosition.updated = Cramos.Now();
            this.db.upsert<Position>(pPosition);
            pAsset.setPosition(pPosition);

            var update = new PositionUpdate(pTS, pAsset.id/*, (int)pOriginalState*//*, (int)pPosition.state, pPosition.id, pPosition.getCost(), pPosition.getPNL(), pPosition.account);

            Bus.notifySynchronized(update);
        }*/

    }
}
