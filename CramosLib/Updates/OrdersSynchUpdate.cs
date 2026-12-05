using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    public class OrdersSynchUpdate : Update
    {

        public List<ExchangeOrder> orders;

        public OrdersSynchUpdate(List<ExchangeOrder> pOrders) : base(Cramos.Now())
        {
            orders = pOrders;
        }

    }
}
