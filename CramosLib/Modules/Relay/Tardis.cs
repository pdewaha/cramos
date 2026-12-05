using Cramos    ;
using Google.Protobuf.WellKnownTypes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class Tardis
    {
        private Cramos cramos;
        private TardisWebsocket socket;
        private TardisAPI api;
        private Assets assets;

        public Tardis(Cramos pCramos)
        {
            cramos = pCramos;
        }
 
        public void init(Assets pAssets)
        {
            this.assets = pAssets;
            this.api = new TardisAPI(pAssets, this.cramos.config.tardisEndpoint, cramos.config.tardisDevAPIKey);
            this.socket = new TardisWebsocket(this.cramos.config.tardisEndpoint, cramos.config.tardisDevAPIKey);
        }

        public TardisAPI getAPI()
        {
            return this.api;
        }

        public void stopStream()
        {
            this.socket.close();
        }

        public void stream(Action<EXU> pCallback)
        {
            new Thread(() =>
            {
                this.socket.start(this.assets, pCallback, null, null);

            }).Start();

        }

        async public Task close()
        {
            if (this.socket != null) 
            this.socket.close();
        }
    }
}
