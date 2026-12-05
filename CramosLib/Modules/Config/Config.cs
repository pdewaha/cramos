using Npgsql;
using Salaros.Configuration;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class Config : Module
    {

        public Cramos.ENV env;

        private ConfigParser configFile;
        private string? resolvedConfigPath;

        public Config PROD => this.getByEnvironnement(Cramos.ENV.PROD);
        public Config LAB => this.getByEnvironnement(Cramos.ENV.LAB);
        public Config TEST => this.getByEnvironnement(Cramos.ENV.TEST);

        public Config(Cramos pCramos) : base(pCramos)
        {

        }

        public Config(Cramos pCramos, Cramos.ENV pEnv, ConfigParser pConfigFile, string? pResolvedConfigPath = null) : base(pCramos)
        {
            this.env = pEnv;
            this.configFile = pConfigFile;
            this.resolvedConfigPath = pResolvedConfigPath;
        }

        public Config getByEnvironnement(Cramos.ENV pEnv)
        {
            return new Config(this.cramos, pEnv, this.configFile, this.resolvedConfigPath);
        }

        public string? getResolvedConfigPath() => this.resolvedConfigPath;

        private string? resolveConfigFilePath()
        {
            var candidates = new List<string>();

            var cliPath = this.cramos.getOptions()?.config;
            if (!string.IsNullOrWhiteSpace(cliPath))
                candidates.Add(cliPath);

            var envPath = Environment.GetEnvironmentVariable("CRAMOS_CONFIG");
            if (!string.IsNullOrWhiteSpace(envPath))
                candidates.Add(envPath);

            var dataFolder = this.cramos.getOptions()?.folder;
            var fileNames = new[] { Settings.DEFAULT_CONFIG_FILE, "default.ini", Settings.LEGACY_CONFIG_FILE };

            if (!string.IsNullOrWhiteSpace(dataFolder))
            {
                foreach (var name in fileNames)
                    candidates.Add(Path.Combine(dataFolder, "etc", name));
            }

            foreach (var baseDir in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                if (string.IsNullOrWhiteSpace(baseDir))
                    continue;

                foreach (var name in fileNames)
                {
                    candidates.Add(Path.Combine(baseDir, "etc", name));
                    candidates.Add(Path.Combine(baseDir, name));
                }
            }

            return candidates.FirstOrDefault(File.Exists);
        }

        async public override Task<bool> init()
        {
            try
            {
                this.env = this.cramos.environment.Value;

                var settings = new ConfigParserSettings
                {
                    MultiLineValues = MultiLineValues.Simple | MultiLineValues.AllowValuelessKeys | MultiLineValues.QuoteDelimitedValues,
                    Culture = CultureInfo.InvariantCulture
                };

                this.resolvedConfigPath = this.resolveConfigFilePath();

                if (!string.IsNullOrWhiteSpace(this.resolvedConfigPath) && File.Exists(this.resolvedConfigPath))
                {
                    this.configFile = new ConfigParser(this.resolvedConfigPath, settings);
                    Log.info("CONFIG", "Loaded configuration from (" + this.resolvedConfigPath + ")");
                }
                else
                {
                    this.configFile = new ConfigParser(settings);
                    Log.warning("CONFIG", "No config file found; relying on environment variables and defaults");
                }
            }
            catch (Exception e)
            {
                Log.error("CONFIG", "Error parsing config (" + e.Message + ")");
                return false;
            }

            return true;
        }

        private string? getFromIniSection(string? pSection, string pKey)
        {
            if (this.configFile == null || string.IsNullOrWhiteSpace(pSection) || string.IsNullOrWhiteSpace(pKey))
                return null;

            var value = this.configFile.GetValue(pSection, pKey, (string?)null);
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private string? getFromEnvVars(params string[] pEnvNames)
        {
            var envPrefix = "CRAMOS_" + this.env.ToString().ToUpperInvariant() + "_";

            foreach (var name in pEnvNames)
            {
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                if (name.StartsWith("CRAMOS_", StringComparison.OrdinalIgnoreCase))
                {
                    var envSpecific = envPrefix + name.Substring("CRAMOS_".Length);
                    var envVal = Environment.GetEnvironmentVariable(envSpecific);
                    if (!string.IsNullOrWhiteSpace(envVal))
                        return envVal.Trim();
                }

                var val = Environment.GetEnvironmentVariable(name);
                if (!string.IsNullOrWhiteSpace(val))
                    return val.Trim();
            }

            return null;
        }

        public string? getValue(string pKey, string pEnvName, string? pDefaultValue = null, params string[] pAltEnvNames)
        {
            var envCandidates = new List<string> { pEnvName };
            if (pAltEnvNames != null && pAltEnvNames.Length > 0)
                envCandidates.AddRange(pAltEnvNames);

            var fromEnv = this.getFromEnvVars(envCandidates.ToArray());
            if (fromEnv != null)
                return fromEnv;

            var fromEnvSection = this.getFromIniSection(this.env.ToString(), pKey);
            if (fromEnvSection != null)
                return fromEnvSection;

            var fromDefaultSection = this.getFromIniSection(Settings.DEFAULT_ACCOUNT_KEY, pKey);
            if (fromDefaultSection != null)
                return fromDefaultSection;

            return pDefaultValue;
        }

        private int getIntValue(string pKey, string pEnvName, int pDefaultValue)
        {
            var raw = this.getValue(pKey, pEnvName, null);
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : pDefaultValue;
        }

        private double getDoubleValue(string pKey, string pEnvName, double pDefaultValue)
        {
            var raw = this.getValue(pKey, pEnvName, null);
            return double.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var parsed) ? parsed : pDefaultValue;
        }

        private bool getBoolValue(string pKey, string pEnvName, bool pDefaultValue)
        {
            var raw = this.getValue(pKey, pEnvName, null);
            if (raw == null)
                return pDefaultValue;

            if (bool.TryParse(raw, out var parsed))
                return parsed;

            if (raw == "1") return true;
            if (raw == "0") return false;
            return pDefaultValue;
        }

        public (string endpoint, string account, string key, string secret) getAccountKeys(string pPrefix)
        {
            var prefix = pPrefix.ToUpperInvariant();
            var account = this.cramos.getAccount();
            var sanitizedAccount = account.ToUpperInvariant().Replace("-", "_");

            string resolveField(string field)
            {
                var envCandidates = new List<string>();
                if (!string.Equals(account, Settings.DEFAULT_ACCOUNT_KEY, StringComparison.OrdinalIgnoreCase))
                    envCandidates.Add($"CRAMOS_{sanitizedAccount}_{prefix}_{field.ToUpperInvariant()}");

                envCandidates.Add($"CRAMOS_{prefix}_{field.ToUpperInvariant()}");

                var fromEnv = this.getFromEnvVars(envCandidates.ToArray());
                if (fromEnv != null)
                    return fromEnv;

                var fromAcc = this.getFromIniSection(account, prefix + field) ?? this.getFromIniSection(account, prefix.ToLowerInvariant() + field);
                if (fromAcc != null)
                    return fromAcc;

                var fromEnvSection = this.getFromIniSection(this.env.ToString(), prefix + field) ?? this.getFromIniSection(this.env.ToString(), prefix.ToLowerInvariant() + field);
                if (fromEnvSection != null)
                    return fromEnvSection;

                var fromDefault = this.getFromIniSection(Settings.DEFAULT_ACCOUNT_KEY, prefix + field) ?? this.getFromIniSection(Settings.DEFAULT_ACCOUNT_KEY, prefix.ToLowerInvariant() + field);
                return fromDefault ?? "";
            }

            return (resolveField("endpoint"), resolveField("account"), resolveField("key"), resolveField("secret"));
        }

        public int commitInterval => this.getIntValue("commitinterval", "CRAMOS_COMMIT_INTERVAL", Settings.COMMIT_INTERVAL);

        public double maxLeverage => this.getDoubleValue("maxleverage", "CRAMOS_MAX_LEVERAGE", Settings.MAX_LEVERAGE);
        public double freeBudgetSafetyMargin => this.getDoubleValue("freebudgetsafetymargin", "CRAMOS_FREE_BUDGET_SAFETY_MARGIN", 1.5d);
        public double maxBudgetSharePerRunner => this.getDoubleValue("maxbudgetshareperrunner", "CRAMOS_MAX_BUDGET_SHARE_PER_RUNNER", 0.5d);
        public double maxLatency => this.getDoubleValue("maxlatency", "CRAMOS_MAX_LATENCY", 1d);

        public string redisHost => this.getValue("redishost", "CRAMOS_REDIS_HOST", "127.0.0.1")!;
        public int redisPort => this.getIntValue("redisport", "CRAMOS_REDIS_PORT", 6379);
        public string redisDB => this.getValue("redisdb", "CRAMOS_REDIS_DB", "0")!;
        public string? redisPass => this.getValue("redispass", "CRAMOS_REDIS_PASS", null, "REDIS_PASSWORD");

        public string dbName => this.getValue("dbname", "CRAMOS_DB_NAME", "cramos", "PGDATABASE")!;
        public string dbHost => (this.env == this.cramos.environment && !string.IsNullOrWhiteSpace(this.cramos.getOptions()?.db)) ? this.cramos.getOptions().db : this.getValue("dbhost", "CRAMOS_DB_HOST", "127.0.0.1", "PGHOST")!;
        public string dbPort => this.getValue("dbport", "CRAMOS_DB_PORT", "5432", "PGPORT")!;
        public string dbUser => this.getValue("dbuser", "CRAMOS_DB_USER", "cramos", "PGUSER")!;
        public string dbPass => this.getValue("dbpass", "CRAMOS_DB_PASS", "", "PGPASSWORD")!;
        public string? dbConnectionString => this.getValue("dbconnectionstring", "CRAMOS_DB_CONNECTION_STRING", null);

        public string getDbConnectionString()
        {
            if (!string.IsNullOrWhiteSpace(this.dbConnectionString))
                return this.dbConnectionString;

            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = this.dbHost,
                Port = int.TryParse(this.dbPort, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) ? port : 5432,
                Database = this.dbName,
                Username = this.dbUser,
                Password = this.dbPass,
                IncludeErrorDetail = true,
                KeepAlive = 300,
                Timeout = 250,
                CommandTimeout = 0,
                Pooling = false
            };

            return builder.ConnectionString + ";ArrayNullabilityMode=PerInstance";
        }

        public bool socialEnabled => this.getBoolValue("socialenabled", "CRAMOS_SOCIAL_ENABLED", false);
        public bool sanEnabled => this.getBoolValue("sanenabled", "CRAMOS_SAN_ENABLED", false);

        public string sanApiKey => this.getValue("sanapikey", "CRAMOS_SAN_API_KEY", "")!;
        public string sanClientName => this.getValue("sanclient", "CRAMOS_SAN_CLIENT", "Cramos")!;
        public string tardisDevAPIKey => this.getValue("tardisdevapikey", "CRAMOS_TARDIS_API_KEY", "")!;
        public string tardisEndpoint => this.getValue("tardisendpoint", "CRAMOS_TARDIS_ENDPOINT", "https://api.tardis.dev")!;

        public string? TargetMail => this.getValue("mail", "CRAMOS_TARGET_MAIL", null);

        public string? SMTP_USER => this.getValue("smtpuser", "CRAMOS_SMTP_USER", null);
        public string? SMTP_PASS => this.getValue("smtppass", "CRAMOS_SMTP_PASS", null);
        public string? SMTP_HOST => this.getValue("smtphost", "CRAMOS_SMTP_HOST", null);
        public int SMTP_PORT => this.getIntValue("smtpport", "CRAMOS_SMTP_PORT", 587);

        public string syncHost => this.getValue("synchost", "CRAMOS_SYNC_HOST", Settings.HOSTS.TryGetValue(this.env, out var host) ? host : "localhost")!;
        public string syncUser => this.getValue("syncuser", "CRAMOS_SYNC_USER", "cramos")!;
        public string syncRemotePath => this.getValue("syncremotepath", "CRAMOS_SYNC_REMOTE_PATH", "/home/cramos")!;
        public string syncLocalPath => this.getValue("synclocalpath", "CRAMOS_SYNC_LOCAL_PATH", this.cramos.getOptions()?.folder ?? "/home/cramos")!;
        public string sshStrictHostKeyChecking => this.getValue("sshstricthostkeychecking", "CRAMOS_SSH_STRICT_HOST_KEY_CHECKING", "accept-new")!;

    }
}
