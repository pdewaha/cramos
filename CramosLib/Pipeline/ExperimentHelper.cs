using Dapper.Contrib.Extensions;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using static Tensorflow.RunOptions.Types;

namespace Cramos
{
    public class ExperimentHelper
    {
        public static void wipe()
        {
            Cramos.get().db.Query<Experiment>("DELETE FROM experiment");
        }

        public static void logListing(long[] pFilter=null)
        {
            List<Experiment> experiments;

            if (pFilter == null)    
                experiments = Cramos.get().db.Query<Experiment>("SELECT * FROM experiment order by fitness desc");
            else
                experiments = Cramos.get().db.Query<Experiment>("SELECT * FROM experiment where id IN ("+pFilter.Select(x=>x.ToString()).limit(99999)+") order by fitness desc");

            var m = new Matrix(12, true);

            foreach (var e in experiments)
            {

                e.fillMatrix(m);

                e.parameters.fillMatrixByVariables(m, true);

            }

            if (experiments.Count() == 0)
                Log.console("Empty list");

            m.printVertical(x => Log.console(x, true));
        }
    
    }
}
