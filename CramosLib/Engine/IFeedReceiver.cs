using Cramos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public interface IFeedReceiver
    {
        public EXU.TYPE feeds { get; }
        public EXU.TYPE triggers { get; }
        public void receiveFeed(Asset pAsset, Instrument pHistory, EXU pUpdate);
    }
}
