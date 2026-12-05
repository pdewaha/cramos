using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public interface IBookListener
    {
        void OnTrade(long price, uint size, EXU.SIDE side);
        void OnBookUpdate(EXU msg);
    }
}
