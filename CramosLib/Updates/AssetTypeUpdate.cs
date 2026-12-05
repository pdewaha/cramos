using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    public class AssetTypeUpdate : Update
    {
        public string account { get; set; }

 
        public AssetTypeUpdate() : base ()
        {

        }
        public AssetTypeUpdate(DateTimeOffset pTS, long pID, string pAccount) : base (pTS)
        {
            this.asset = pID;
            this.account = pAccount;
  
        }

        public override long getHash()
        {
            return (long)asset;
        }

        public override string ToString()
        {
            return base.ToString() + " (" + Utils.Unpack(this.asset.Value) + ")";
        }

        
    }
}
