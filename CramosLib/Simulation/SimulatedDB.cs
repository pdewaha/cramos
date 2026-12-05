using Cramos;
using Dapper;
using Dapper.Contrib.Extensions;
using Newtonsoft.Json;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class SimulatedDB : DB
    {
        public static bool MATERIALIZE_PNLS = false;

        private static SemaphoreSlim semaphore = new SemaphoreSlim(1);

        private static Dictionary<string, ExchangeOrder> exchangeOrders;
        private static Dictionary<Guid, OrderUpdate> orderUpdates;
        private static Dictionary<long, List<PNL>> pnls;

        public SimulatedDB(Cramos pCramos, bool pUseLocking, NpgsqlConnection pConnection) : base(pCramos, pUseLocking, pConnection)
        {

            pnls = new Dictionary<long, List<PNL>>();
            exchangeOrders = exchangeOrders ?? new Dictionary<string, ExchangeOrder>();
            orderUpdates = orderUpdates ?? new Dictionary<Guid, OrderUpdate>();
        }

        public void wipe()
        {
            try
            {
                semaphore.Wait();

                pnls.Clear();
                orderUpdates.Clear();
                exchangeOrders.Clear();
            }
            finally
            {
                semaphore.Release();
            }
        }

        override public bool upsert<T>(T pObj) where T : class
        {
            if (typeof(T) == typeof(OrderUpdate))
            {

                return true;
            }

            if (typeof(T) == typeof(ExchangeOrder))
            {
                if ((pObj as ExchangeOrder).id!=null)
                    exchangeOrders[(pObj as ExchangeOrder).id] = pObj as ExchangeOrder;

                return true;
            }



            return base.upsert(pObj);
        }
        

        public override bool insert<T>(T pObj) where T : class
        {
            if (typeof(T) == typeof(PNL) && MATERIALIZE_PNLS == false)
            {
                try
                {
                    semaphore.Wait();

                    var pnl = pObj as PNL;

                    if (pnls.ContainsKey(pnl.asset) == false)
                        pnls.Add(pnl.asset, new List<PNL>() { pnl });
                    else
                        pnls[pnl.asset].Add(pnl);


                }
                finally
                {
                    semaphore.Release();
                }

                return true;
            }

            return base.insert(pObj);
        }

        public override bool setExchangeOrderState(long pAssetID, ExchangeOrder.STATE pState, string pAccount)
        {

            return true;
        }

        public override ExchangeOrder getOrderByRid(OrderUpdate pUpdate, long pAssetID)
        {
            /*    if (Broker.HINTS_ALLOWED && pUpdate.hint.HasValue)
                    return exchangeOrders.ContainsKey(pUpdate.hint.Value) ? exchangeOrders[pUpdate.hint.Value] : null; // this.exchangeOrders.Values.Where(x=>x.rid==pRid).FirstOrDefault();
            */
            return exchangeOrders.ContainsKey(pUpdate.rid) ? exchangeOrders[pUpdate.rid] : null; // this.exchangeOrders.Values.Where(x=>x.rid==pRid).FirstOrDefault();
        }

        public override List<PNL> loadPNLs(long pRunID)
        {

            if (MATERIALIZE_PNLS)
                return base.loadPNLs(pRunID);

            try
            {
                semaphore.Wait();

                return pnls.SelectMany(x => x.Value).ToList();
            }
            finally
            {
                semaphore.Release();
            }

            return null;
        }

        /*
        public override List<Position> loadPositions(long pRunID)
        {
            if (MATERIALIZE_POSITIONS)
                return base.loadPositions(pRunID);

            try
            {
                semaphore.Wait();

                return positions.Values.ToList();
            }
            finally
            {
                semaphore.Release();              
            }

            return null;
        }*/
    }
}

