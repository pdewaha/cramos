using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    public abstract class DDL
    {
        public string SEARCH_PATH;

        public DDL()
        {
            SEARCH_PATH = null;
        }

        public string deriveFromType<T>(string pSchema, bool pFlatten=true) where T : class
        {           
            if (pSchema.Contains("<dynamic>") == false)
                return pSchema;
            
            return pSchema.Replace("<dynamic>", String.Join(",\n", Utils.classToTable<T>(pFlatten)));            
        }

        public abstract string getCreation();
        public abstract string getTriggers();
        public abstract string getFunctions();

    }
}
