using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    /**
     *   public long sequence { get; set; }
        public DateTimeOffset datetime { get; set; }
        public long asset { get; set; }
        public DateTimeOffset created { get; set; }

        // For spooling
        public List<EXU> exus { get; set; }
        
        // meta info
        public DateTimeOffset? minimum { get; set; }
        public DateTimeOffset? maximum { get; set; }

    */
    public static class DataFileTools
    {
        public static void inspect(DataFile pF)
        {

            var m = new Matrix(16);

            m.add("Seq", pF.sequence);
            m.add("Date", pF.datetime.R());
            m.add("Asset", Utils.Unpack(pF.asset));
            m.add("Created", pF.created.R());
            m.add("EXUs", pF.exus.Count());
            m.add("Min", pF.minimum.R());
            m.add("Max", pF.maximum.R());
                     
            m.add("NULL ID EXUS", pF.exus.Where(x => x.id == 0).Count());
            m.add("NULL ASSET EXUS", pF.exus.Where(x => x.asset == 0).Count());
            m.add("VALIDE BASE SEQ", pF.sequence != 0 ? "Y" : "N");
            m.add("UNTYPED EXUS ", pF.exus.Where(x => ((int)x.type)== 0).Count());

            var order = validateOrder(pF.exus);

            m.add("EXU TS ORDER VALID", order.tsOrder ? "Y" : "N");
            m.add("EXU ID ORDER VALID", order.idOrder ? "Y" : "N");

            foreach (var i in Utils.analyze<EXU>(pF.exus, x => x.type))
            {
                m.add("#"+i.Key, i.Value.R().PadLeft(10));
            }

            m.printHorizontal();

            Log.console("");

        }

        public static string validateTypes(List<EXU> pEXUS)
        {/*
            foreach (var exu in pEXUS)
            {
                if (exu.type == EXU.TYPE.OB_SNAPSHOT)
                {
                    if (exu.asks == null || exu.asks.Count() < Settings.MINIMUM_ORDERBOOK_ENTIRES_PER_SIDE)
                        return "Invalid OB_SNAPSHOT asks array";

                    if (exu.bids == null || exu.bids.Count() < Settings.MINIMUM_ORDERBOOK_ENTIRES_PER_SIDE)
                        return "Invalid OB_SNAPSHOT bids array";
                }
            }
            */
            return null;
        }

        public static (bool tsOrder, bool idOrder) validateOrder(List<EXU> pEXUS) 
        {

            var tsOrderOk = true;
            var orderOk = true;

            for (var i = 1; i < pEXUS.Count(); i++)
            {

                if (pEXUS[i - 1].id >= pEXUS[i].id)
                {
                    orderOk = false;
                    break;
                }

                if (pEXUS[i - 1].clientTS > pEXUS[i].clientTS)
                {
                    orderOk = false;
                    break;
                }
            }

            return (tsOrderOk, orderOk);
        }
    }
}
