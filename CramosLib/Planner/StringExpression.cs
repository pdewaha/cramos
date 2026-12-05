using SharpLearning.Optimization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Cramos
{
    public class StringExpression
    {

        //private int? count;
        private decimal? min, max;
        private decimal[] elements;         

        public StringExpression() 
        { 
        } 

        public decimal[] getElements() => this.elements;

        public bool parseFrom(string pExpression)
        {

            var value = pExpression;

            Decimal d;
            NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

            if (decimal.TryParse(value, style, CultureInfo.InvariantCulture, out d) || (pExpression.StartsWith("[") && pExpression.EndsWith("]") && decimal.TryParse(value, style, CultureInfo.InvariantCulture, out d)))
            {
                this.elements = new decimal[] { d };
                return true;
            }

            if (value.StartsWith("[") && value.EndsWith("]") && value.Contains(",") == false && value.Contains("/")==false)
            {
                return parseRange(value);
            }


            if (value.StartsWith("[") && value.EndsWith("]") && value.Contains(",") == false)
            {
                return parseRangeWithLen(value);
            }

            if (value.Contains(","))
            {
                return parseList(value);
            }


            return false;
        }

        public decimal getScalar() =>this.elements.First();

        public bool isScalar => this.elements != null && this.elements.Count() == 1;


        // https://regex-generator.olafneumann.org/?sampleText=%5B-1-(-5)%2F0.1%5D&flags=i&onlyPatterns=false&matchWholeLine=false&selection=1%7CFloating%20point%20number%20(with%20optional%20exponent)
        private bool parseRange(string pValue)
        {
            var regex = new Regex(@"^\[([0-9.-]?[\d]*)-([0-9.-]+)]$", RegexOptions.IgnoreCase);
            //var regex = new Regex(@"[0-9-+,.\s]");
            var matches = regex.Matches(pValue);
            if (matches.Count != 1 || matches[0].Groups.Count !=3)
                return false;

            var start = matches[0].Groups[1].Value;
            var stop = matches[0].Groups[2].Value;

            if (start.isDouble() == false || stop.isDouble() == false)
                return false;

            var dStart = decimal.Parse(start, CultureInfo.InvariantCulture);
            var dStop = decimal.Parse(stop, CultureInfo.InvariantCulture);
      

            var ddStart = Math.Min(dStart, dStop);
            var ddStop = Math.Max(dStart, dStop);

            if (ddStart >= ddStop)
                return false;

            this.min = ddStart;
            this.max = ddStop;
            
            return true;
        }

        // [-1-(-5)/0.1]
        // https://regex-generator.olafneumann.org/?sampleText=%5B-1-(-5)%2F0.1%5D&flags=i&onlyPatterns=false&matchWholeLine=false&selection=1%7CFloating%20point%20number%20(with%20optional%20exponent)
        private bool parseRangeWithLen(string pValue)
        {
            var regex = new Regex(@"^\[([0-9.-]?[\d]*)-([0-9.-]+)\/([0-9.-]+)\]$", RegexOptions.IgnoreCase);
            //var regex = new Regex(@"[0-9-+,.\s]");
            var matches = regex.Matches(pValue);
            if (matches.Count != 1 || matches[0].Groups.Count != 4)
                return false;

            var start = matches[0].Groups[1].Value;
            var stop = matches[0].Groups[2].Value;
            var steps = matches[0].Groups[3].Value;

            if (start.isDouble() == false || stop.isDouble() == false || steps.isDouble() == false)
                return false;

            var dStart = decimal.Parse(start, CultureInfo.InvariantCulture);
            var dStop = decimal.Parse(stop, CultureInfo.InvariantCulture);
            var dSteps = decimal.Parse(steps, CultureInfo.InvariantCulture);

            var ddStart = Math.Min(dStart, dStop);
            var ddStop = Math.Max(dStart, dStop);

            if (dSteps < 2 || ddStart >= ddStop)
                return false;

            var delta = (ddStop - ddStart) / ((decimal)dSteps - 1);

            var sequence = new List<decimal>();

            for (var i = 0; i < dSteps; i++)
                sequence.Add(ddStart + (i * delta));

            this.elements = sequence.ToArray();

            return true;
        }


        // a,b,c,d
        private bool parseList(string pValue)
        {
            var value = pValue.Trim(']').Trim('[');

            this.elements = value.Split(",").Where(x => x != null && x.Length > 0).Select(x => (decimal)decimal.Parse(x, CultureInfo.InvariantCulture)).ToArray();

            return true;
        }


        public IParameterSpec toParameterSpec()
        {
            if (this.min.HasValue && this.max.HasValue)
                return new MinMaxParameterSpec((double)this.min.Value, (double)this.max.Value, Transform.Linear, Utils.AllNumbersAreIntegers((double)this.min.Value, (double)this.max.Value) ? ParameterType.Discrete : ParameterType.Continuous);

            return new GridParameterSpec(this.elements.Select(x => (double)x).ToArray());
        }
    }
}
