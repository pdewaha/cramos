using Dapper.Contrib.Extensions;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Conclusion
    {

        public List<string> errors { get; set; }
        public List<string> messages { get; set; }

        public Conclusion() : base()
        {
            errors = new List<string>();
            messages = new List<string>();
        }


        

        public void Clear()
        {
            if (this.errors != null)
                this.errors.Clear();

            if (this.messages != null)
                this.messages.Clear();
        }

        [JsonIgnore]
        public bool success => errors == null || errors.Count == 0;

        public string getFirstError()
        {
            return this.errors != null && this.errors.Count() > 0 ? this.errors.First() : null;
        }

        public void addError(string pObject, string pError)
        {
            this.errors.Add("["+pObject+"] "+pError);
        }

        
        public void merge(Conclusion pC)
        {
            if (pC.errors != null && pC.errors.Count()>0)
                foreach (var error in pC.errors)
                    this.errors.Add(error);

            if (pC.messages != null && pC.messages.Count() > 0)
                foreach (var msg in pC.messages)
                    this.messages.Add(msg);
        }

        public string getFirstMessage()
        {
            return this.messages != null && this.messages.Count() > 0 ? this.messages.First() : null;
        }

        public void addMessage(string pError)
        {
            this.messages.Add(pError);
        }


        /*
        // Labels
        [JsonIgnore]
        public double maxdrawdown { get; set; }
        [JsonIgnore]
        public double maxtimeframe { get; set; }
        [JsonIgnore]
        public double mingain { get; set; }
        [JsonIgnore]
        public double labels { get; set; }*/
    }
}
