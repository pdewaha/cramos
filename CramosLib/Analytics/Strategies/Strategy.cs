using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tensorflow.Contrib.Train;

namespace Cramos
{

    [Table("strategy")]
    public class Strategy
    {


        [ExplicitKey]
        public long id { get; set; }
        public string source { get; set; }
        public DateTimeOffset created {get; set; }
        public DateTimeOffset updated { get; set; }

        public string label { get; set; }
        public string strategy { get; set; }
        public ModelPackage models { get; set; }
        public Params parameters { get; set; }
 
        public Strategy()
        {

        }

        public static Strategy fromExperiment(string pLabel, Experiment pE, Params pParms)
        {
            return new Strategy()
            {
                id = Cramos.get().db.getID(),
                source = Cramos.get().environment + pE.id.ToString(),
                created = Cramos.RealNow(),
                updated = Cramos.RealNow(),
                label = pLabel,
                strategy = pE.strategy,
                parameters = pE.parameters.cloneAndMerge(pParms)
            };
        }

        public static Strategy load(long pID)
        {
            return Cramos.get().db.get<Strategy>(pID);
        }

        public static bool classOrStrategyExists(string pReference)
        {
            if (Utils.classExists<UniqueAssetStrategy>(pReference))
                return true;


            return fromDB(pReference) != null;
        }

        public static Strategy fromDB(string pID)
        {
            if (pID.isNumeric()) {
                var pack = Cramos.get().db.get<Strategy>(long.Parse(pID));
                if (pack != null)
                    return pack;
            }

            var packs = Cramos.get().db.Query<Strategy>("SELECT * FROM strategy where label ilike @label", new { label = pID });
            if (packs == null || packs.Count != 1)
                return null;

            return packs.First();
        }


        public override string ToString()
        {
            return "Strategy "+this.id+"\t"+this.strategy+"\t with label "+(this.label ?? "<empty>");
        }

       
        public void fillMatix(Matrix pM, bool pAddAssets=false)
        {
            pM.add("ID", this.id.R(), 10);

            if (pAddAssets)
                pM.add("#Assets", this.parameters.workitems.Length, 10);
            
            pM.add("Assets", this.parameters.workitems.limit(999));
            
            pM.add("Label", this.label, 18);
            pM.add("Created", Utils.roundToDay(this.created).R(false));
            pM.add("Updated", Utils.roundToDay(this.updated).R(false));
            pM.add("Strategy", this.strategy, 25);
          //  pM.add("Model", this.haveModel() ? "y" : "n", 10);

            this.parameters.fillMatrixByVariables(pM);
        }
        /*
        public bool haveModel()
        {
            return this.models.encodedModel!=null;
        }
        */
    }
}
