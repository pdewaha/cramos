using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Cramos
{
    public class Token
    {
        protected string literal;

        public string key;
        protected string[] values;
        protected Assets assets;

        public Token(string pLiteral)
        {
            literal = pLiteral;
        }

        public string getValue()
        {
            return this.values.First();
        }

        public string[] getValues()
        {
            return this.values;
        }

        public bool parse(Assets pAssets=null)
        {
            try
            {
                this.assets = pAssets;

                if (literal.Contains(":"))
                    return this.dissect(literal, ":");


                if (literal.Contains("="))
                    return this.dissect(literal, "=");


            }
            catch (Exception ex)
            { 
            }

            return false;
        }

        private bool dissect(string pLiteral, string pSeperator)
        {
            var items = pLiteral.Split(pSeperator);

            this.key = items[0];

            if (this.parseValues(items[1]) == false)
                return false;

            this.values = this.values.Where(x => x != null && x.Trim().Length > 0).ToArray();

            var success = this.values.Count() > 0 && this.key.Trim().Length > 0;


            Log.debug("PARSING", (success ? "SUCCESS" : "FAILED") + "> " + this.key + " = " + String.Join('\t', values));

            return true;
        }
        // plan simulator start=-10 strategy=TestStrategy BTCUSDT

        private bool parseValues(string pValue)
        {
            // here
            if (pValue.ToLower().StartsWith("assets(") && pValue.EndsWith(")") && this.assets != null)
                return parseAsAssets(pValue.Substring("assets(".Length, pValue.Length-"assets()".Length));

            /*
            if (pValue.StartsWith("[") && pValue.EndsWith("]") && pValue.Contains(",")==false)
                return parseRange(pValue, out this.values);

            if (pValue.Contains(","))
                return parseList(pValue);
            */
            this.values = new string[1] { pValue };

            return true;
        }

        // [-1-(-5)/0.1]
        // https://regex-generator.olafneumann.org/?sampleText=%5B-1-(-5)%2F0.1%5D&flags=i&onlyPatterns=false&matchWholeLine=false&selection=1%7CFloating%20point%20number%20(with%20optional%20exponent)
        private bool parseRange(string pValue, out string[] values)
        {

            values = null;

            var regex = new Regex(@"^\[([0-9.-]+)-([0-9.-]+)\/([0-9.-]+)\]$", RegexOptions.IgnoreCase);
            //var regex = new Regex(@"[0-9-+,.\s]");
            var matches = regex.Matches(pValue);
            if (matches.Count != 1 || matches[0].Groups.Count!=4)
                return false;

            var start = matches[0].Groups[1].Value;
            var stop = matches[0].Groups[2].Value;
            var steps = matches[0].Groups[3].Value;

            if (start.isDouble() == false || stop.isDouble() == false || steps.isDouble() == false)
                return false;

            var dStart = double.Parse(start, CultureInfo.InvariantCulture);
            var dStop= double.Parse(stop, CultureInfo.InvariantCulture);
            var dSteps =double.Parse(steps, CultureInfo.InvariantCulture);

            if (dSteps < 2 || dStart>=dStop)
                return false;

            var delta = (dStop - dStart) / ((double)dSteps-1);

            var sequence = new List<double>();

            for (var i=0; i< dSteps;i++)            
                sequence.Add(dStart+(i*delta));

            values = sequence.Select(x=>x.ToString()).ToArray();

            return true;
        }


        // a,b,c,d
        private bool parseList(string pValue)
        {
            var value = pValue.Trim(']').Trim('[');

            this.values = value.Split(",").Where(x=>x != null && x.Length>0).ToArray();

            return true;
        }

        // a,b,c,d
        private bool parseAsAssets(string pValue)
        {         
            var items = pValue.Split(",");
            var set = this.assets.getUsingPolicy(items);

            this.values = set.getSelected(Asset.FLAGS.WHITELISTED).ToSymbols().OrderBy(x=>x).ToArray();

            return true;
        }
    }
}
