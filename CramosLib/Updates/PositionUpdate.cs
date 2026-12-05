using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class PNLUpdate : AssetTypeUpdate, ifSpoolable
    {
        public Position position;
        public PNL pnl;
        public PNLUpdate() : base ()
        {

        }
        public PNLUpdate(DateTimeOffset pTS, long pAssetID, Position pPosition, PNL pPNL, string pAccount) : base(pTS, pAssetID, pAccount)
        {
            this.pnl = pPNL;
            this.position = pPosition;
        }
    }
}
