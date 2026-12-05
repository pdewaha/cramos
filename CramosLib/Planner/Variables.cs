using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using Tensorflow;

namespace Cramos
{


    public class Variables 
    {
        public Dictionary<string, string> expressions { get; set; }
        public Dictionary<string, Decimal> instances { get; set; }

        public Variables()
        {
            this.expressions = new Dictionary<string, string>();
            this.instances = new Dictionary<string, Decimal>();
        }

        public StringExpression getStringExpression(string pName)
        {
            var se = new StringExpression();

            var expression = this.getExpression(pName);

            return expression!=null && se.parseFrom(expression) ? se : null;
        }

        public string getExpression(string pName) => this.expressions.ContainsKey(pName.ToLower()) ? this.expressions[pName.ToLower()] : null;
        public Decimal? get(string pName) => this.instances.ContainsKey(pName.ToLower()) ? this.instances[pName.ToLower()] : null;

        public void setExpression(string name, string value)
        {
            if (new StringExpression().parseFrom(value)==false)
                throw new Exception("Illegal expression ("+value+") on variable ("+name+")");

            name = name.ToLower();

            if (this.expressions.ContainsKey(name))
            {
                this.expressions[name] = value;
            }
            else
            {
                this.expressions.Add(name, value);
            }
        }
        public decimal? getInstance(string name) => this.instances.ContainsKey(name.ToLower()) ? this.instances[name.ToLower()] : null; 

        public void setInstance(string name, decimal? value)
        {
            name = name.ToLower();

            if (value.HasValue==false && this.instances.ContainsKey(name))
            {
                this.instances.Remove(name);
                return;
            }

            if (this.instances.ContainsKey(name))
            {
                this.instances[name] = value.Value;
            }
            else
            {
                this.instances.Add(name, value.Value);
            }
        }

        public Dictionary<string, string> toMap()
        {
            return this.expressions;
        }

        public bool isModified(string name)
        {
            return this.expressions.ContainsKey((string)name.ToLower());
        }

        public Variables cloneAndMerge(Variables pNewDefaultValues)
        {
            var result =  new Variables() { expressions = new Dictionary<string, string>(this.expressions), instances = new Dictionary<string, decimal>(this.instances)};

            if (pNewDefaultValues == null)
                return result;

            foreach (var item in pNewDefaultValues.expressions)
            {
                if (result.expressions.ContainsKey(item.Key))
                    result.expressions[item.Key] = item.Value;  
                else 
                    result.expressions.Add(item.Key, item.Value);   
                
            }

            foreach (var item in pNewDefaultValues.instances)
            {
                if (result.instances.ContainsKey(item.Key))
                    result.instances[item.Key] = item.Value;
                else
                    result.instances.Add(item.Key, item.Value);
            }
            return result;
        }

        public void fillMatrix(Matrix pM)
        {
            foreach (var item in this.expressions)            
                pM.add("@" + item.Key, this.instances.ContainsKey(item.Key) ? this.instances[item.Key].ToString() : item.Value);
            
        }

        public void fillMatrixByVariables(Matrix pM)
        {
            foreach(var item in this.expressions)
            {
                pM.add("Name", "@"+item.Key);
                pM.add("Value", this.instances.ContainsKey(item.Key) ? this.instances[item.Key].ToString() : item.Value);
            }
        }
        /*
        public decimal[] parseFor(string pExpression)
        {
            var se = new StringExpression();

            if (se.parseFrom(pExpression) == false)
                return null;


            return (decimal?[]) se.getElements();
        }      */   
    }
     
}
