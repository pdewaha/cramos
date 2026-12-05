using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{

    public class Result
    {
        bool success;
        string message;

        public Result(bool pSuccess, string pMessage = null)
        {
            success = pSuccess;
            message = pMessage;
        }
    

        public bool isSuccess()
        {
            return success;
        }

        public string getMessage()
        {
            return message;
        }
    }
}