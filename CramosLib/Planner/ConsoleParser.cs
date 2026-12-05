using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class ConsoleParser
    {

        public Cramos cramos;
        public List<Token> tokens;
        public Assets assets;

        public ConsoleParser(Cramos pParser)
        {
            cramos = pParser;            
        }

        async public Task<bool> parse(string[] pInput, Assets pAssets)
        {
            this.tokens = new List<Token>();
            this.assets = pAssets;

            if (pInput == null) {
                Log.console("Parse error: No input");
                return false;
            }

            Log.debug("PARSER", "Parsing: " + String.Join(' ', pInput));

            var literals = pInput.Where(x => x.Contains(':') && x.Split(':').Count() == 2 || x.Contains('=') && x.Split('=').Count()==2);

            foreach (var literal in literals)
            {
                var token = new Token(literal);
                if (token.parse(this.assets))
                    this.tokens.Add(token);
            }
            /*
            if (tokens.Count() == 0)
            {
                Log.console("Parse error: No valid tokens");
                return false;
            }*/

            return true;
        }


        public bool fill (Params pTarget) 
        {
            var properties = pTarget.GetType().GetProperties();
            var tokenList = this.getTokenList();

            foreach (var pi in properties)
            {
                try
                {
                    tokenList.Remove(pi.Name);

                    var token = this.getToken(pi.Name);
                    if (token != null && pi.PropertyType.IsSubclassOf(typeof(Params)) == false)
                    {

                        object value = null;

                        var type = getRealType(pi.PropertyType);

                        if (pi.PropertyType.IsArray)
                        {
                            value = this.getValues(type, token.getValues());
                        }
                        else
                        {
                            value = this.getValue(type, token.getValue());
                        }

                       // pi.SetValue(pTarget, value);
                        pTarget.set(pi.Name, value);
                    }
                } catch (Exception ex)
                {
                    Log.error("CONSOLE", "Error parsing property ("+pi.Name+")");
                }
            }

            foreach (var tokenName in tokenList)
            {
                var value = this.getToken(tokenName);

                if (value.getValues().Count()>0)
                    pTarget.set(tokenName, value.getValues().First());
//                pTarget._modified.Add(tokenName, value.getValues());


/*
                List<double> items = new List<double>();

                foreach (var item in value.getValues())
                {
                    if (Utils.isDouble(item) == false)
                        items = null;
                    else 
                        items.Add(double.Parse(item));
                }
                
                if (items!=null)
                    pTarget._modified.Add(tokenName, items.ToArray());*/
                
            }

            return true;
        }

        private Type getRealType(Type pType)
        {
            if (pType.IsGenericType && pType.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                return Nullable.GetUnderlyingType(pType);
            }

            return pType;
        }

        private object getValue(Type pType, string pValue)
        {            
            if (pType == typeof(double))
                return Double.Parse(pValue, CultureInfo.InvariantCulture);

            if (pType == typeof(decimal))
                return decimal.Parse(pValue, CultureInfo.InvariantCulture);

            if (pType == typeof(string))
                return pValue;

            if (pType == typeof(bool))
                return pValue.matchYes();

            if (pType == typeof(DateTimeOffset))
                return Cramos.RealNow().AddDays(-Math.Abs(Double.Parse(pValue)));

            return null;
        }

        private object getValues(Type pType, string[] pValues)
        {
            
            var type = pType.GetElementType();

            if (type == typeof(double))
                return pValues.Select(x => this.getValue(type, x)).Cast<double>().ToArray();

            if (type == typeof(string))
                return pValues.Select(x => this.getValue(type, x)).Cast<string>().ToArray();

            if (type == typeof(bool))
                return pValues.Select(x => this.getValue(type, x)).Cast<bool>().ToArray();

            if (type == typeof(DateTimeOffset))
                return pValues.Select(x => this.getValue(type, x)).Cast<DateTimeOffset>().ToArray();

            return null;
        }

        private List<string> getTokenList() => this.tokens.Select(x => x.key.ToLower()).ToList();
        
        private Token getToken(string pName)
        {
            return this.tokens.Where(x => x.key.ToLower() == pName.ToLower()).FirstOrDefault();
        }
    }
}
