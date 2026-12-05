using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace Cramos
{
    public class Bus
    {
        private static IBus _instance;

        public static IBus instance
        {
             get {
                if (_instance == null)
                {
                    _instance = new LinearBus(Cramos.get());
                    _instance.start();
                }

                    return _instance;
             }
            set
            {
                _instance = value;
            }
        }

        public static void setBus(IBus pBus)
        {
            instance = pBus;
            instance.start();
        }


        public static IBus get()
        {
            return instance;   
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void notifySynchronized(iUpdate pUpdate)
        {
            instance.notifySynchronized(pUpdate);
        }

        public static void notifyNetwork(iUpdate pUpdate)
        {
            instance.notifyNetwork(pUpdate);        
        }

        public static void broadcast(string pMessage)
        {
            instance.broadcast(pMessage);
        }

        public static void notify(iUpdate pUpdate)
        {
            instance.notify(pUpdate);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void publishData(Asset pAsset, EXU pEXU)
        {
            instance.publishData(pAsset, pEXU);
        }

        public static void notifyLocal(iUpdate pUpdate, bool pHighPriority = false, bool pThrottle = true)
        {
            instance.notifyLocal(pUpdate, pHighPriority, pThrottle);
        }
    }
}
