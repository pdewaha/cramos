using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorboard;
using Tensorflow.Training;

namespace Cramos 
{
    public static class PumpAlyzer
    {
         
        public static void inspect(List<EXU> q)
        {

            StringHistogram quotes = new("MBP1");
            StringHistogram mbo = new("MBO");
            StringHistogram general = new("Types");
            StringHistogram status = new("Status");
            StringHistogram definitions = new("InstrumentDefs");

  

            foreach (var item in q)
            {
                //Log.console(q.ToString());

                general.push(item.type.ToString());

                if (item.type == EXU.TYPE.MOB)
                    mbo.push(item.action.ToString());

                if (item.type == EXU.TYPE.STATUS)
                    status.push(item.status.ToString());

                if (item.type == EXU.TYPE.MBP1)
                    quotes.push(item.action.ToString());

                if (item.type == EXU.TYPE.DEFINITIONS)
                    definitions.push(item.action.ToString());

            }



            general.print();
            mbo.print();
            status.print();
            quotes.print();
            definitions.print();

        }
    }
}
