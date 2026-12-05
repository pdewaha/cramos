using Dapper.Contrib.Extensions;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;

namespace Cramos
{
    public class Params : Context
    {
        public Variables Variables { get; set; }

        public Params()
        {
            this.Variables = new Variables();
        }
         
         
        public int getDuration()
        {
            return (int) Math.Ceiling((this.stop.Value - this.start.Value).TotalDays);
        }

        public string describe(bool pIncludeExpressions=true)
        {
            string output = "";        

            var result = this.getVariables(true);

            output = "workitems=[" + string.Join(',', this.workitems) + "]\n";
            foreach (var item in result)
                if (item.name!="workitems")
                    output += item.name+"="+item.valueAsString+"\n";

            if (pIncludeExpressions)
                foreach (var item in this.Variables.expressions)
                    output += "#"+item.Key + "=" + item.Value + "\n";

            foreach (var item in this.Variables.instances)
                output += "@" + item.Key + "=" + item.Value + "\n";


            return output;
        }

        public string describeVars(string[] pConstrains=null) => "["+String.Join(',', this.Variables.instances.Where(x=> pConstrains == null || pConstrains.Contains(x.Key)).Select(x => x.Key + "=" + x.Value))+"]";

        [Var]
        public string[] workitems { get; set; }


        // remotable trader
        [Var]
        public double? tradesize { get; set; }
        [Var]
        public double? price { get; set; }

        [Var()]
        public decimal? takeprofit { get; set; }
        [Var()]
        public decimal? stoploss { get; set; }
        [Var()]
        public decimal? leverage { get; set; } = 1m;


        // Models
        [Var]
        public double timing { get; set; }
        [Var]
        public string subaccount { get; set;  }
        [Var]
        public bool ignorecoherence { get; set; }
        [Var]
        public string featurize { get; set;  }

        [Var]
        public string split { get; set; } = "series";
        [Var]
        public bool labeling { get; set; } = true;
        [Var]
        public bool ml { get; set; } = true;
        [Var]
        public double minaccuracy { get; set; }
        [Var]
        public bool simulate { get; set; }
        [Var]
        public string output { get; set; }

        // lamplight

        // Optimize switches to bayesian optimization scan mode
        [Var]
        public bool postprocess { get; set; } = false;
        [Var]
        public bool optimize { get; set; } = true;
        [Var]
        public double iterations { get; set; } = 10;
        [Var]
        public double startpoints { get; set; } = 30;
        [Var]
        public double minprogress { get; set; } = 0.3d;
        [Var]
        public string fitness { get; set; }


        // strategy hyperparms

        [Var]
        public string strategy { get; set; }
        [Var]
        public bool simonly { get; set; } = false;

        [Var]
        public bool validateonly { get; set; } = false;

        [Var]
        public bool learnonly { get; set; } = false;

        [Var]
        public bool rebalance { get; set; } = false;


        [Var]
        public string model { get; set; }

        [Var]
        public double workers { get; set; } = 1;

        [Var]
        public double? count { get; set; }
        [Var]
        public bool isolation { get; set; }
        [Var]
        public bool unique { get; set; }
        [Var]
        public long? id { get; set; }
        [Var]
        public long? masterid { get; set; }
        [Var]
        public long? magicCookie { get; set; }
        [Var]
        public long? service { get; set; }
        [Var]
        public bool refresh { get; set; }
        [Var]
        public bool rebuild { get; set; }
        [Var]
        public bool recheck { get; set; }
        [Var]
        public string env { get; set; }
        [Var]
        public string mode { get; set; }
        [Var]
        public bool logging { get; set; }
        [Var]
        public string logfile { get; set; }
        [Var]
        public bool save { get; set; }

        [Var]
        public bool debug { get; set; }


        // debugging and and logging
        [Var]
        public string label { get; set; }
        [Var]
        public string server { get; set; }
        [Var]
        public bool profile { get; set; }
        [Var]
        public bool verbose { get; set; }
        [Var]
        public string report { get; set; }
        [Var]
        public bool livelog { get; set; }
        [Var]
        public bool logbook { get; set; }


        // Time period in operations to consider, e.g. reboiling etc
        [Var]
        public DateTimeOffset? start { get; set; }
        [Var]
        public DateTimeOffset? stop { get; set; }


        // Parms for trader or simulator
        [Var]
        public double budget { get; set; }
        [Var]
        public bool realTrading { get; set; }


        // General runner settings
        [Var]
        public bool synchronize { get; set; }

        // IMPORTER configuration
        [Var]
        public bool social { get; set; }


        override public void fillMatrixByVariables(Matrix pM, bool pOnlyModified = true)
        {
     
                base.fillMatrixByVariables(pM, pOnlyModified);
                this.Variables.fillMatrix(pM);
       
        }
         

        public void set(string pName, object? value)
        {
            foreach (var pi in this.GetType().GetProperties())
                if (pi.Name.ToLower() == pName.ToLower())
                {
                    pi.SetValue(this, value);
                    return;
                }

            this.Variables.setExpression(pName, value.ToString());
        }

        public string printContextForConfirmation()
        {
            var output = "";
             
            var result = this.getVariables(true);

            //output += "\tName".PadRight(30, ' ')+("Value\n".PadLeft(40,' '));

            foreach (var item in result)
                output += "   "+item.name.PadRight(25, ' ') + (item.valueAsString.PadLeft(30, ' ')) +"\n";

            foreach (var item in this.Variables.expressions)
                output += "#  " + item.Key.PadRight(25, ' ') + (item.Value.PadLeft(30, ' ')) + "\n";


            return output;
        }
         
        public MLDataSet.SPLIT getSplitMethod() => this.split.ToLower() == "shuffle" ? MLDataSet.SPLIT.SHUFFLE : MLDataSet.SPLIT.SERIES;

        public override Params cloneAndMerge(Params pNewDefaultValues = null)
        {
            var newValue = base.cloneAndMerge(pNewDefaultValues);

            foreach (var tuple in this.getVariables(false))
                if (Object.Equals(tuple.value, tuple.def) == false)
                    newValue.set(tuple.name, tuple.value);

            if (pNewDefaultValues!=null)
                foreach (var tuple in pNewDefaultValues.getVariables(false))
                    if (Object.Equals(tuple.value, tuple.def)==false)
                        newValue.set(tuple.name, tuple.value);

            newValue.Variables = this.Variables.cloneAndMerge(pNewDefaultValues?.Variables);

            return newValue;
        }
    }
}
