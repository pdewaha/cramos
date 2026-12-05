using System.Text.RegularExpressions;

namespace Cramos
{
    public class AssetPolicy
    {
        protected List<string> whitelist;

        private class keywords
        {
            public keywords(Func<Asset, bool> pQualifier, params string[] pTerms)
            {
                qualifier = pQualifier;
                terms = pTerms;
            }

            public string[] terms;
            public Func<Asset, bool> qualifier;
        }

        private static List<keywords> dictionary = new List<keywords>()
        {
            new keywords(x=>x.isEnabled, "enabled"),
            new keywords(x=>x.isWhitelisted, "whitelisted", "whites", "white"),
            new keywords(x=>x.isWhitelisted==false, "blacklisted", "blacks", "black"),
            new keywords(x=>x.isFundamental, "fundamental"),
            new keywords(x=>x.isLogged, "logged"),
            new keywords(x=>x.isSane==false, "defect", "defects"),
            new keywords(x=>x.isSane, "sane", "sanes"),
            new keywords(x=>x.getType()==Asset.TYPE.SPOT, "spot", "spots"),
            new keywords(x=>x.getType()==Asset.TYPE.FUTURE, "future", "futures"),
        };

        public AssetPolicy Merge(AssetPolicy pAP)
        {
            this.whitelist.AddRange(pAP.whitelist);
            this.whitelist = this.whitelist.Distinct().ToList();

            return this;
        }

        public bool isEmpty => this.whitelist.Count == 0;
        public int Hash()
        {
            return String.Join("-", this.whitelist).GetHashCode();
        }
        public AssetPolicy()
        {
            setPattern(new List<string>() {});
        }


        public AssetPolicy(string pWhitelist)
        {
            if (pWhitelist != null)
                setPattern(new List<string>() { pWhitelist });
            else
                setPattern(new List<string>() { });
        }

        public AssetPolicy(string[] pWhitelist)
        {
            setPattern(new List<string>(pWhitelist));
        }

        public AssetPolicy(List<string> pWhitelist)
        {
            setPattern(pWhitelist);
        }

        public override string ToString()
        {
            return this.whitelist.limit(99);
        }
        public void setPattern(List<string> pWhitelist)
        {
            if (this.whitelist==null)
                this.whitelist = new List<string>();    

            this.whitelist.Clear();

            foreach (var item in pWhitelist)
                this.addPattern(item);
        }

        public void addPattern(string pPattern)
        {
            if (pPattern.Contains(","))
            {
                foreach (var pattern in pPattern.Split(','))
                    this.whitelist.Add(pattern);
            } else                
                this.whitelist.Add(pPattern);
        }

        public List<string> getPattern()
        {
            return this.whitelist;
        }
    
        public bool isMatch(Asset pAsset)
        {
         //   Log.console("Matching " + pAsset.symbol);

            foreach (var pattern in this.whitelist)
                if (this.isPatternMatch(pattern, pAsset))
                    return true;

            return false;
        }

        private bool isPatternMatch(string pPattern, Asset pCandidate)
        {
 
            var qualifier = getActionForKeyword(pPattern);
            if (qualifier != null)
                return qualifier(pCandidate);

            bool negation = false;
            string pattern = null;
            if (pPattern.StartsWith("!")) { 
                pattern = pattern.Substring(1);
                negation = true;
            } else
                pattern = pPattern;

            if (pattern.StartsWith('*') == false)
                pattern = "*"+pattern;

            if (pattern.EndsWith('*') == false)
                pattern = pattern+"*";


            var match = pCandidate.id.ToString() == pPattern;
            match = match || Regex.IsMatch(pCandidate.symbol, "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$", RegexOptions.IgnoreCase);
            match = match || Regex.IsMatch(pCandidate.fqsymbol, "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$", RegexOptions.IgnoreCase);

            return negation ^ match;
        }

        public static bool isSupportedKeyword(string pKeyword)
        {          
            return getActionForKeyword(pKeyword)!=null;
        }

        private static Func<Asset, bool> getActionForKeyword(string pParm)
        {
            var p = pParm.ToLower().Trim();

            foreach (var item in AssetPolicy.dictionary)
            {
                foreach (var term in item.terms)
                {
                    if (term == p)
                        return item.qualifier;
                }
            }

            return null;
        }
    }
}
