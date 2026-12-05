using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    [Table("account")]
    public class Account
    {

        [ExplicitKey]
        public string exchange { get; set; }
        [ExplicitKey]
        public string subaccount { get; set; }
        [ExplicitKey]
        public string quote { get; set; }
        public DateTimeOffset updated { get; set; }

        public decimal budget { get; set; }
        public decimal free { get; set; }
        public decimal maxleverage { get; set; }
        public decimal leverage { get; set; }


        /*    public decimal makerfee { get; set; }
            public decimal takerfee { get; set; }*/

        public Account()
        {

        }

        public Account(ExchangeClient.EXCHANGE pX, string pQuote, string pSubaccount)
        {
            this.exchange = pX.ToString();
            this.quote = pQuote;
            this.subaccount     = pSubaccount;  
        }

        public ExchangeClient.EXCHANGE getExchange()
        {
            return Utils.parseEnumAs<ExchangeClient.EXCHANGE>(this.exchange);
        }

        public bool isStableCoin()
        {
            return this.quote == Settings.STABLE_COIN;
        }
    }


}
