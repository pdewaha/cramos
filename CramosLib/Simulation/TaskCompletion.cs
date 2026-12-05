using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos 
{
    internal class TaskCompletion : TaskCompletionSource
    {
        public int direction;

        public TaskCompletion(int pDirection) : base(/*TaskContinuationOptions.ExecuteSynchronously*/)
        {
            this.direction = pDirection;
        }


    }
}
