using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class Exit
    {
        public enum CODES
        {
            OK                      = 0,
            RESTART                 = 1,
            INIT_ERROR              = 2,
            START_ERROR             = 3,
            NO_ASSETS               = 4,
            EXCEPTION               = 5,
            WRONG_ARGUMENTS         = 6,
            IMPORTER_IMPORT_ERROR   = 7,              
            NO_STORAGE_FOLDER       = 8,
            INCOMPLETE_ASSETS       = 9,
            INVALID_TIMEFRAME       = 10,
            NO_BUDGET               = 11,
            NO_BINARY               = 12,
            RUNNER_ERROR            = 13,
            SPAWN_ERROR             = 14,
            COMMANDLINE_PARSE_ERROR = 15,
            USER_REQUEST            = 16,
            KILLED                  = 17,
        };
    }
}
