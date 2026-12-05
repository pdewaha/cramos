using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public interface IBus
    {

        public void start();
        public void broadcast(string pMessage);
        public void notifySynchronized(iUpdate pUpdate);
        public void notifyLocal(iUpdate pUpdate, bool pHighPriority = false, bool pThrottle = true);
        public void notifyNetwork(iUpdate pUpdate);
        public void notify(iUpdate pUpdate);
        public void flush();
        public void publishData(Asset pAsset, EXU pEXU);


    }
}
