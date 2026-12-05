using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class MaterializedHistoryEnded : Update
    {
        public DateTimeOffset? start;
        public DateTimeOffset? stop;

        public MaterializedHistoryEnded() : base ()
        {

        }
        public MaterializedHistoryEnded(DateTimeOffset pTS) : base (pTS)
        {
        }

    }
}
