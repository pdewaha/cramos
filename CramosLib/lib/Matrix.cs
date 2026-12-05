using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Terminal.Gui.Trees;

namespace Cramos
{
    public class Matrix
    {
        public const int PADDING_ENUMERATE = 6;
        private Dictionary<string, List<string[]>> data;
        private int padding;
        private List<int> rows;
        private bool enumerate;
        private Dictionary<string, int?> widths;
        private int depth;

        public Matrix(int pPadding = 10, bool pEnumerate = false)
        {
            this.enumerate = pEnumerate;
            this.padding = pPadding;
            this.data = new Dictionary<string, List<string[]>>();
            this.widths = new Dictionary<string, int?>();
            this.rows = new List<int>();
        }

        public void addRow()
        {
            if (this.data.Count() > 0)
                this.rows.Add(this.data.First().Value.Count());
        }

        public void Clear(int pPadding)
        {
            this.padding = pPadding;
            this.data.Clear();
            this.widths.Clear();
            this.rows.Clear();
        }

        public void add(string pLabel, string pStrings, int? pWidth = null)
        {
            add(pLabel, new string[] { pStrings }, pWidth);
        }

        public void add(string pLabel, long pData, int? pWidth = null)
        {
            add(pLabel, pData.ToString(), pWidth);
        }

        public void add(string pLabel, int pData, int? pWidth = null)
        {
            add(pLabel, new string[] { pData.ToString() }, pWidth);
        }

        public void add(string pLabel, string[] pData, int? pWidth = null)
        {

            if (this.data.ContainsKey(pLabel) == false)
                this.data[pLabel] = new List<string[]>();

            this.data[pLabel].Add(pData);

            if (pWidth.HasValue && pWidth.Value > 0)
                this.widths[pLabel] = pWidth;
            else
            if (pWidth.HasValue && pWidth.Value < 0)
            {
                var currentLen = this.widths.ContainsKey(pLabel) && this.widths[pLabel].HasValue ? this.widths[pLabel].Value : 0;
                this.widths[pLabel] = Math.Max(currentLen, Math.Max(pData.Length + (4 * Math.Abs(pWidth.Value)), pLabel.Length + 4));
            }
            else
                this.widths[pLabel] = this.padding;

            this.depth = Math.Max(this.depth, pData.Count());
        }


        public void addFrom<C, T>(IEnumerable<C> pO, Func<T, string> pSelector) where C : class
        {
            foreach (var o in pO)
                this.addFrom<C, T>(o, pSelector);
        }

        public void addFrom<C, T>(C pO, Func<T, string> pSelector) where C : class
        {
            PropertyInfo[] properties = typeof(C).GetProperties();
            foreach (PropertyInfo property in properties)
                if (property.PropertyType.Equals(typeof(T)))
                    this.add(property.Name, pSelector((T)property.GetValue(pO)));

        }

        private string printHeaders()
        {
            var message = this.enumerate ? "#".PadRight(PADDING_ENUMERATE) : "";
            int i = 0;
            foreach (var item in this.data.Keys)
            {
                int width = this.widths[item] ?? this.padding;

                message += i++ > 0 ? item.PadLeft(width) : item.PadRight(width);
            }

            return message;
        }

        public string printVertical(Action<string> pOutput = null, int? pOnlyTopX = null, bool pPrintBottomHeaders = false)
        {
            var result = "";

            var output = pOutput ?? (x => Log.console(x));

            if (this.data.Count == 0)
                return "";

            var message = this.printHeaders();

            output(message);
            result += message + "\n";

            var index = 0;
            var cont = true;
            var line = 0;
            do
            {
                if (this.rows.Contains(index))
                    this.printRow(output);


                for (var k = 0; k < this.depth; k++)
                {
                    message = this.enumerate && this.data.Where(x => x.Value.Count > index).Count() > 0 ? (index + 1).ToString().PadRight(PADDING_ENUMERATE) : "";

                    int i = 0;
                    foreach (var item in this.data.Keys)
                    {
                        var literal = (this.data[item].Count() > index && this.data[item][index].Count() > k ? this.data[item][index][k] : "");

                        literal = literal ?? "<null>";


                        var width = this.widths[item] ?? this.padding;
                        var isNumber = Utils.isDouble(literal.Trim().Replace(" ", ""));

                        message += i++ > 0 ? literal.PadLeft(width) : literal.PadRight(width);
                    }

                    cont = this.data.Max(x => x.Value.Count()) > index;
                    output(message);
                    result += message + "\n";

                }

                index++;

                if (this.depth > 1)
                {
                    output("");
                    result += "\n";
                }


                if (pOnlyTopX.HasValue && line++ > pOnlyTopX.Value)
                {
                    if (pPrintBottomHeaders)
                    {
                        var mm = this.printHeaders() + "\n";
                        output(mm);
                        result += mm + "\n";
                    }

                    var m = "*** only (" + line + "/" + this.data.First().Value.Count() + ") shown";
                    output(m);
                    result += m + "\n";
                    return result;
                }

            } while (cont);

            if (pPrintBottomHeaders)
            {
                var m = this.printHeaders();
                output(m);
                result += m + "\n";
            }

            return result;
        }

        private void printRow(Action<string> pOutput)
        {

            var message = this.enumerate ? "".PadRight(PADDING_ENUMERATE, '-') : "";

            foreach (var item in this.data.Keys)
                message += "".PadRight(this.widths[item] ?? this.padding, '-');

            pOutput(message);
        }

        public string printHorizontal(Action<string> pOutput = null, int? pFirstPadding = null, int? pOnlyTopX = null)
        {
            var result = "";
            var output = pOutput ?? (x => Log.console(x));

            int index = 1;
            int line = 0;
            foreach (var item in this.data.Keys)
            {
                var message = this.enumerate ? index.ToString() : "";

                message += item.PadRight(pFirstPadding.HasValue ? pFirstPadding.Value : this.padding * 2);

                index++;

                var j = 0;
                foreach (var datum in this.data[item])
                    message += datum.First().PadRight(j++ == -1 && pFirstPadding.HasValue ? pFirstPadding.Value : this.padding * 2);

                output(message);
                result += message;

                if (pOnlyTopX.HasValue && line++ > pOnlyTopX.Value)
                {
                    output("*** only (" + line + "/" + this.data.First().Value.Count() + ") shown");
                    break;
                }
            }

            return result;
        }


        public static void ify(IEnumerable<(string k, string v)> pV)
        {
            var m = new Matrix(16);

            foreach (var i in pV)
                m.add(i.k, i.v, -1);

            m.printVertical();
        }
    }
}
/*
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Terminal.Gui.Trees;

namespace Cramos
{
    public class Matrix
    {
        public const int PADDING_ENUMERATE = 6;
        private Dictionary<string, List<string[]>> data;
        private int padding;
        private List<int> rows;
        private bool enumerate;
        private Dictionary<string, int?> widths;
        private int depth;

        public Matrix(int pPadding=10, bool pEnumerate=false)
        {
            this.enumerate = pEnumerate;
            this.padding = pPadding; 
            this.data = new Dictionary<string, List<string[]>>();
            this.widths = new Dictionary<string, int?>();
            this.rows = new List<int>();
        }

        public void addRow()
        {
            if (this.data.Count()>0)
                this.rows.Add(this.data.First().Value.Count());
        }

        public void Clear(int pPadding)
        {
            this.padding = pPadding;
            this.data.Clear();
            this.widths.Clear();
            this.rows.Clear();
        }

        public void add(string pLabel, string pStrings, int? pWidth = null)
        {
            add(pLabel, new string[] { pStrings }, pWidth);
        }

        public void add(string pLabel, long pData, int? pWidth = null)
        {
            add(pLabel, pData.ToString(), pWidth);
        }

        public void add(string pLabel, int pData, int? pWidth = null)
        {
            add(pLabel, new string[] { pData.ToString() }, pWidth);  
        }

        public void add(string pLabel, string[] pData, int? pWidth=null)
        {

            if (this.data.ContainsKey(pLabel) == false)
                this.data[pLabel] = new List<string[]>();

            this.data[pLabel].Add(pData);

            if (pWidth.HasValue && pWidth.Value > 0)
                this.widths[pLabel] = pWidth;
            else
            if (pWidth.HasValue && pWidth.Value < 0 )
            {
                var currentLen = this.widths.ContainsKey(pLabel) && this.widths[pLabel].HasValue ? this.widths[pLabel].Value : 0;
                this.widths[pLabel] = Math.Max(currentLen, Math.Max(pData.Length+(4*Math.Abs(pWidth.Value)), pLabel.Length+4));
            }
            else
                this.widths[pLabel] = this.padding;

            this.depth = Math.Max(this.depth, pData.Count());
        }


        public void addFrom<C, T>(IEnumerable<C> pO, Func<T, string> pSelector) where C : class
        {
            foreach (var o in pO)
                this.addFrom<C, T>(o, pSelector);
        }

        public void addFrom<C, T>(C pO, Func<T, string> pSelector) where C : class
        {
            PropertyInfo[] properties = typeof(C).GetProperties();
            foreach (PropertyInfo property in properties)
                if (property.PropertyType.Equals(typeof(T)))
                    this.add(property.Name, pSelector((T)property.GetValue(pO)));

        }

        private string printHeaders()
        {
            var message = this.enumerate ? "#".PadRight(PADDING_ENUMERATE) : "";
            int i = 0;
            foreach (var item in this.data.Keys)
            {
                int width = this.widths[item] ?? this.padding;

                message += i++>0 ? item.PadLeft(width) : item.PadRight(width);
            }

            return message;
        }

        public string printVertical(Action<string> pOutput = null, int? pOnlyTopX = null, bool pPrintBottomHeaders = false)
        {
            var result = "";

            var output = pOutput ?? (x => Log.console(x));

            if (this.data.Count == 0)
                return "";

            var message = this.printHeaders();

            output(message);
            result += message + "\n";

            var index = 0;
            var cont = true;
            var line = 0;
            do
            {
                if (this.rows.Contains(index))
                    this.printRow(output);


                for (var k = 0; k < this.depth; k++)
                {
                    message = this.enumerate && this.data.Where(x => x.Value.Count > index).Count() > 0 ? (index + 1).ToString().PadRight(PADDING_ENUMERATE) : "";

                    int i = 0;
                    foreach (var item in this.data.Keys)
                    {
                        var literal = (this.data[item].Count() > index && this.data[item][index].Count() > k ? this.data[item][index][k] : "");
                        var width = this.widths[item] ?? this.padding;
                        var isNumber = Utils.isDouble(literal.Trim().Replace(" ", ""));

                        message += i++ > 0 ? literal.PadLeft(width) : literal.PadRight(width);
                    }

                    cont = this.data.Max(x => x.Value.Count()) > index;
                    output(message);
                    result += message + "\n";

                }

                index++;

                if (this.depth > 1)
                {
                    output("");
                    result += "\n";
                }


                if (pOnlyTopX.HasValue && line++ > pOnlyTopX.Value)
                {
                    if (pPrintBottomHeaders)
                    {
                        var mm = this.printHeaders() + "\n";
                        output(mm);
                        result += mm + "\n";
                    }

                    var m = "*** only (" + line + "/" + this.data.First().Value.Count() + ") shown";
                    output(m);
                    result += m + "\n";
                    return result;
                }

            } while (cont);

            if (pPrintBottomHeaders) {
                var m = this.printHeaders();
                output(m);
                result += m + "\n";
            }

            return result;
        }

        private void printRow(Action<string> pOutput)         {

            var message = this.enumerate ? "".PadRight(PADDING_ENUMERATE, '-')  : "";

            foreach (var item in this.data.Keys)
                message += "".PadRight(this.widths[item] ?? this.padding, '-');

            pOutput(message);
        }

        public string printHorizontal(Action<string> pOutput=null, int? pFirstPadding = null, int? pOnlyTopX = null)
        {
            var result = "";
            var output = pOutput ?? (x => Log.console(x));

            int index = 1;
            int line = 0;
            foreach (var item in this.data.Keys)
            {
                var message = this.enumerate ? index.ToString() : "";
                    
                message += item.PadRight(pFirstPadding.HasValue ? pFirstPadding.Value : this.padding*2);

                index++;

                var j = 0;
                foreach (var datum in this.data[item])
                    message += datum.First().PadRight(j++ == -1 && pFirstPadding.HasValue ? pFirstPadding.Value : this.padding*2);

                output(message);
                result += message;

                if (pOnlyTopX.HasValue && line++ > pOnlyTopX.Value)
                {
                    output("*** only (" + line + "/" + this.data.First().Value.Count() + ") shown");
                    break;
                }
            }

            return result;
        }


        public static void ify(IEnumerable<(string k, string v)> pV) 
        {
            var m = new Matrix(16);

            foreach (var i in pV)
                m.add(i.k, i.v, -1);

            m.printVertical();
        }
    }
}
*/