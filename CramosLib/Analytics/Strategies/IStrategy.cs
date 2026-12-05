using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    public interface IStrategy
    {
        [Flags]
        public enum FLAGS
        {

            MUTE = 1,
            WIPEPOSITIONS = 2,
            MUTEIFRELEASE = 4,
            VERBOSE = 8
        }

        public FLAGS flags { get; }
    }
}
