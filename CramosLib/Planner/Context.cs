using Google.Protobuf.WellKnownTypes;
using MemoryPack.Formatters;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Tensorflow;
using TorchSharp.Modules;
using static Plotly.NET.StyleParam.LinearAxisId;

namespace Cramos
{
    public class VarAttribute : Attribute
    {
        public Fabric.STAGE stage { get; set; } = Fabric.STAGE.FEATUREBUILDER;
        public string description { get; set; }
        public bool signature { get; set; } = true;
        //public bool simonly { get; set; } = false;
    }

    abstract public class Context
    {

        private Dictionary<string, string> sourceExpressions = new Dictionary<string, string>();

        public struct VarDescription 
        {
            public string name;
            public object value;
            public object def;
            public string valueAsString;
            public string defAsString;
            public bool modified;
            public string description;
            public string type;
            public PropertyInfo pi;
            public VarAttribute var;
            public string source;
        }

        virtual public void setVarsFromParams(Params pParams)
        {
            this.sourceExpressions.Clear();

            foreach (var item in this.getVariables(false))
            {
                var v = pParams.Variables.get(item.name);

                if (v.HasValue)
                {

                    if (item.pi.PropertyType == typeof(Decimal?) || item.pi.PropertyType == typeof(Decimal))
                        item.pi.SetValue(this, v.Value);

                    if (item.pi.PropertyType == typeof(double)  || item.pi.PropertyType == typeof(Decimal?))
                        item.pi.SetValue(this, (double)v.Value);

                    var expr = pParams.Variables.getExpression(item.name);

                    if (expr != null)
                        this.sourceExpressions.Add(item.name.ToLower(), expr);
                    
                }
            }
        }

        public string dumpContext(bool pOnlyModified = true, bool pPrintToo = true, int? pWordWrap = null, bool pConfirmationVersion=false)
        {
            var output = "";

            //Log.console("\nParameters:", true, false);

            var result = this.getVariables(pOnlyModified);

            var m = new Matrix(16);

            this.fillMatrixByVariables(m, pOnlyModified);

            m.printVertical(x => {

                x = x.wrap(pWordWrap ?? 200);

                output += x + "\n";
                if (pPrintToo)
                    Log.console(x, true, false);
            });

            if (pPrintToo)
                Log.console("", true, false);

            return output;
        }

        virtual public void fillMatrixByVariables(Matrix pM, bool pOnlyModified=true)
        {

            var result = this.getVariables(pOnlyModified);
             
            foreach (var item in result)
            {
         
                pM.add(item.name, item.valueAsString ?? item.source ?? "", -1);
            
        /*
                pM.add("Value", item.valueAsString, 40);
                pM.add("Type", item.type, 24);
                pM.add("Default", item.defAsString);
                pM.add("Modified", item.modified.ToString());
                pM.add("SrcExpr", item.source ?? "");
                pM.add("Description", item.description, 50);
        */
            
            }
        }

        virtual public List<VarDescription> getVariables(bool pOnlyModified = false)
        {
            var result = new List<VarDescription>();

            foreach (var pi in this.GetType().GetProperties())
            {
                var var = (VarAttribute)Attribute.GetCustomAttribute(pi, typeof(VarAttribute));

                if (var == null)
                    continue;

                var def = this.GetType().GetProperty(pi.Name).GetValue(Activator.CreateInstance(this.GetType()));

                var val = pi.GetValue(this);
                var typ = pi.PropertyType.ToString().Replace("System.", "");
                if (typ.ToLower().Contains("nullable"))
                {
                    typ = typ.Replace("Nullable`1", "").Replace("[","").Replace("]", "")+"?";
                }


                var vd = new VarDescription()
                {
                    pi = pi,
                    name = pi.Name,
                    modified = Object.Equals(val, def) == false,
                    value = val,
                    def = def,
                    var = var,
                    type = typ,
                    description = (var.description ?? "") + " Stage " + var.stage.ToString(),
                    valueAsString = pi.PropertyType.IsArray ? Utils.printArray<string>(val as string[]) : val == null ? "NULL" : (val.GetType()==typeof(DateTimeOffset) ? (val as DateTimeOffset?).R() :val.ToString()),
                    defAsString = pi.PropertyType.IsArray ? Utils.printArray<string>(def as string[]) : def == null ? "NULL" : def.ToString(),
                    source = this.sourceExpressions.ContainsKey(pi.Name.ToLower()) ? this.sourceExpressions[pi.Name.ToLower()] : ""
                };

                if (pOnlyModified == false ||  vd.modified)
                    result.Add(vd);
            }
            return result;
        }

  
        public virtual Params cloneAndMerge(Params pNewDefaultValues = null)
        {
            var newValue = new Params();

            newValue.sourceExpressions = new Dictionary<string, string>();

            return newValue;
        } 
    }

    public static class ContextHelper
    {
        public static List<PropertyInfo?> getVarProperties(this System.Type t)
        {
            List<PropertyInfo?> result = new List<PropertyInfo?>();

            foreach (var prop in t.GetProperties())
            {
                var foo = (VarAttribute)Attribute.GetCustomAttribute(prop, typeof(VarAttribute));

                if (foo != null)
                    result.Add(prop);

            }

            return result;
        }
    }
}