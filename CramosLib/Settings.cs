using Google.Protobuf.WellKnownTypes;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
    public class Settings
    {
        public enum OB_MODE
        {
            MOB, MBP1
        }


        public const int BARS_DEPTH = 356;
        public const int MIN_SECONDS = 60;
        public const int HOUR_SECONDS = 3600;
        public const int DAY_SECONDS = 86400;
        public const int MicroMetricDepth = 8196;
        public const long NanosPerTick = 100;
        public const long NanosPer100Milliseconds = 100_000_000;
        public const long NanosPer100Microseconds = 100_000;
        public const long NanosPerSecond = 1000_000_000;
        public const long NanosPerHour = 3600*1000_000_000l;
        public const long NanosPer4Hour = 4*3600 * 1000_000_000l;
        public const long NanosPerDay= 24*3600 * 1000_000_000l;

        public static int EXU_TYPES_COUNT = 10;
        public static int PREALLOCATED_MICROMETRICS = 100;

        public const int VERSION = 15;

        public const OB_MODE OrderBookModus = OB_MODE.MBP1;

        public const int DATASET_OLDEST_SCAN_START = 2020;

        public const int RANDOMSEARCH_OPTIMIZATION_COUNT = 2000;
        public const int DEFAULT_MIN_MAX_GRID_STEPS = 10;
        public const double MINIMUM_PREDICTIONS_PER_DAY_TO_QUALIFY = 3;
        public const bool SIM_DUMP_ORDERBOOK_ON_FINISH = false;
        public const double ML_LIB_TRAINING_PERCENTAGE = 0.7;
        public const double MIN_ACCURACY_FOR_SAVING = 0;

        public const bool DEBUG_METRICS = false;
        public const bool WRITE_CSV_COMMENTS = false;

        public const double UNBALANCED_LABEL_THRESHOLD = 0.92d;
        public const bool ENABLE_MICROMETRIC_1000_STATS = false;

        public const bool COMPRESS_DATASETS = true;
        public const int ORDERBOOK_TECHNICAL_DEPTH = 10000000;

        public const string STORAGE_FILE_LOCATION = "storage";
        public const string IMPORT_FOLDER_NAME = "import";


        public const int MIN_TRAINING_SIZE = 256;
        public const bool ENABLE_TA_CACHE = false;

        public const int SIMULATION_TOP_PICKS = 20;
        public const int FEATURE_DATASET_SAMPLE_SIZE = 1024;
        public const string SLOGS_FOLDER_NAME = "slogs";
        public const bool SIMULATOR_ALLOWED_PRECOOKED_CANDLES = true;
        public const string STABLE_COIN = "USDT";
        public const int MINIMUM_ORDERBOOK_ENTIRES_PER_SIDE = 15;
        public const int TARDIS_CSV_LATENCY_IN_HR = 6;
        public const double MAX_LEVERAGE = 3d;
        public const bool STREAM_ORDER_BOOKS = false;
        public const Cron.INTERVAL ORDER_SYNC_INTERVAL = Cron.INTERVAL.Minute;
        public const int NO_TRADING_WARMUP = 10;
        public const string CONNECTION_STRING = "host={0};port={1};database={2};username={3};password={4};Include Error Detail=true;KeepAlive=300;Timeout=250;commandtimeout=0;ArrayNullabilityMode=PerInstance;Pooling=false";
        public const int MAX_TRADES_PER_DAY_PER_ASSET = 1500000;
        public const int FULL_OB_EMISSION = 250; //ms
        public const int OB_DEPTH = 25;
        public const int OB_CHECKSUM_INTERVAL = 2000; //ms
        public const bool DEBUG_DISABLE_CANDLE_COMPUTATIONS = false;
        public const int ORDER_CORRUPTION_COOLOFF = 20; //s
        public const bool IGNORE_EMPTY_HOURLY_SLOGS_IN_VS = true;

        public const int KEEP_X_MODEL_FILES = 60;


        /*
        public const bool USE_SOCIAL = false;
        public const bool USE_SANAPI = true;
        */
        public static DateTimeOffset MINIMUM_DATASET_DEPTH = new DateTimeOffset(Settings.DATASET_OLDEST_SCAN_START, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public const int TRADING_SUSPENSION_DURATION = 10;
        public const int COMMIT_INTERVAL = 5000;

        public static Dictionary<Cramos.ENV, string> HOSTS = new Dictionary<Cramos.ENV, string>() { { Cramos.ENV.TEST, "localhost" }, { Cramos.ENV.LAB, "lab" }, { Cramos.ENV.PROD, "prod" } };

 

        public const int SUBSCRIPTION_TTL = 60;

        public const string DEFAULT_ACCOUNT_KEY = "default";

        public const decimal PROFIT_SAFETY_FACTOR = 1;

        public const double LABEL_HARD_TIMEFRAME_LIMIT = 600;
        public const double MAX_DATASET_DEPTH = 550;
        public const double MAX_GAP_CANDLES = 5760;
        //public static DateTimeOffset DB_START_TIME = new DateTimeOffset(2021, 1, 1, 0,0,0, new TimeSpan(0));

 //       public const double MAX_LEVERAGE = 10d;
      //  public const double FREE_BUDGET_SAFETY_MARGIN_FACTOR = 1.1d;

        public const int COMPUTER_VERSION = 24;

        public const string AUDIT_LOG = "audit.log";

        // Credentials (Santiment, Tardis, exchange keys, SMTP, DB) are loaded at runtime via Config (.ini file or CRAMOS_* environment variables).

        public const int MIN_DEPTH_FOR_DEPTH_CHECK = 150;
        public const bool CHECK_ALWAYS_DEPTH = false;
        public const double SIMULATION_MIN_PRICE_CHANGE = 0.0005;
        

        public const double QUEUE_THROTTLE_THRESHOLD = 150000d;
        public const double QUEUE_THROTTLE_TIMEOUT= 500d; //ms

        public const string PACK_VERSION = "1";
        public const string PACK_FILE_EXTENSION = ".packz."+PACK_VERSION;
        
        
        public const int PLAN_UNFINISHED_TIMEOUT_MINS = 15;
        public const int PARALLEL_PROCESS_LIMIT = 20;
        public const int DB_ACCESS_RECONNECT_LIMIT = 99999999;
        public const int LATENCY_SAMPLES = 3;
        public const double HARD_LATENCY = 300;

        public const bool MUTE = true;
        public const int COMPUTATION_DECIMAL_PRECISION = 3;
        public const string DEFAULT_CONFIG_FILE = "cramos.ini";
        public const string LEGACY_CONFIG_FILE = "default.config";
        
        public const double SYNC_BACKDURATION = -0.4;
        public const int DECIDER_PROPOSITION_COOL_OFF = 10; //ms
        public const int SPOOL_SIZE_DEPTH = 100000;
        public const int SPOOL_INMEMORY_DEPTH = 20000;
        public const int HEARTBEAT_FREQUENCY = 1000;
        //public const double TOTAL_BUDGET_SAFETYMARGIN = 0.5d;

        public const int TRADER_THREADS = 1;
        public const double CANDLE_COMMIT_INTERVAL = 5;
        public const int SOURCES_THROTTLE_TIMEOUT = 250;
        public const double RISK_ASSESSMENT_IMPLIED_ON_GAIN = 0.1;
        public const double ORDER_EXECUTION_DURATION = 0.5; //s

        public const int SIMULATION_THREADS = 4;
        public const double SIMULATION_FEE = 0.0002;
        public const double SIMULATION_LEVERAGE = 1;
        public const double SIMULATION_ACCOUNT_SIZE = 100;
        public const double DDL_TIMEFRAME = 24; // months
        public const LogLevel LOGLEVEL = LogLevel.Debug;

        public const int DEFAULT_INDICATOR_DEPTH = 128;
        public const int MIN_HISTORY_DAY_DEPTH = 31;
       // public const bool PROFILE_MEMORY_USAGE = true;
    }
}
