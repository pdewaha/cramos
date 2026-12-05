using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public interface IDataReceivable
    {
        public void receiveData(Asset pAsset, EXU pUpdate);
    }
}
