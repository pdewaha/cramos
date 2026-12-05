using Dapper.Contrib.Extensions;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class Logger : ConcurrentWorker<LogEntry>, Microsoft.Extensions.Logging.ILogger
    {
        private LogLevel maxLogLevel;
        private bool dbLogging;

        public Logger(Cramos pCramos) : base(pCramos)
        {
            this.dbLogging = true;
        }

        async public override Task<bool> init()
        {
            await base.init();
           
            this.requestPrivateDBAccessor();

            global::Cramos.Log.handler = this.handle;

            //if (this.cramos.getOptions().isWorker() && this.cramos.isTest() == false)

            if (this.cramos.getOptions().isVerbose())
                setLogLevel(Microsoft.Extensions.Logging.LogLevel.Debug);
            else
                setLogLevel(Microsoft.Extensions.Logging.LogLevel.Information);

            //System.Console.ResetColor();


            return true;
        }

        public void handle(LogLevel pLevel, string pTag, string pMessage, string pAdditionnal = null)
        {
            var message = pMessage;// ((pMessage.Substring(0, Math.Min(pMessage.Length, 256));
            var additional = pAdditionnal ?? (pMessage.Length != message.Length ? pMessage : null);

           
            if (IsEnabled(pLevel) || pLevel==LogLevel.Trace)
            {
                var prefix = pLevel.ToString() + " " + pTag + ": ";
                //       System.Diagnostics.Debug.WriteLine((string)(prefix.LogPad() + message+(pAdditionnal != null ? "\n" + pAdditionnal : "")));
                /*
                System.Console.ResetColor();

                if (pLevel == LogLevel.Debug)
                    System.Console.ForegroundColor = ConsoleColor.DarkGray;

                if (pLevel == LogLevel.Error)
                    System.Console.ForegroundColor = ConsoleColor.Red;

                if (pLevel == LogLevel.Warning)
                    System.Console.ForegroundColor = ConsoleColor.Yellow;

                if (pLevel == LogLevel.Trace)
                {
                    System.Console.WriteLine();
                    System.Console.ForegroundColor = ConsoleColor.DarkCyan;
                }

                if (pLevel == LogLevel.Information)
                    System.Console.ResetColor();

                */

                var color = pLevel == LogLevel.Trace ? System.ConsoleColor.Cyan : System.ConsoleColor.Gray;

                //Konsole.info(String.Format("{0}", (/*this.cramos.getOptions().getEnv().ToString() + "|" +*/ pTag + "> ").LogPad()), Konsole.TYPE.OUTPUT, color);
                //System.Console.Write("{0}", (this.cramos.getOptions().getEnv().ToString() + "|" + pTag + "> ").LogPad());

                /*
                if (pLevel == LogLevel.Trace)
                    System.Console.ForegroundColor = ConsoleColor.Cyan;
                */

                //System.Console.WriteLine( "{0}{1}", message, pAdditionnal != null ? "\n" + pAdditionnal : "");
                Konsole.info(String.Format("{0}{1}", message, pAdditionnal != null ? "\n" + pAdditionnal : ""));

                if ((int) pLevel >= (int)LogLevel.Information) {
                    enqueue(new LogEntry()
                    {
                        datetime = Cramos.RealNow(),
                        mode = (int)this.cramos.getRunMode(),
                        tag = pTag,
                        message = message,
                        additional = additional,
                        level = (int)pLevel,
                    });

                }

                //System.Console.ResetColor();

            }
        }

        public override Task close()
        {
           // System.Console.ResetColor();
            return base.close();
        }
        async public override Task<bool> start()
        {

            if (await base.start() == false)
                return false;

            return true;
        }

        protected override bool callback(LogEntry pEntry)
        {
            try
            {
                if (dbLogging==false)
                    return true;


                if (pEntry.level>=(int)LogLevel.Warning)
                {
                    pEntry.message = pEntry.message.Length >= 1023 ? pEntry.message.Substring(0, 1022) : pEntry.message;

                    if (this.db.insert<LogEntry>(pEntry) == false)
                    {
                        global::Cramos.Log.console("Disabling logging to db, as there was an exception");
                        dbLogging = false;
                    }
                }

            } catch (Exception e)
            {
                global::Cramos.Log.console("Disabling logging to db, as there was an exception");
                dbLogging = false;
            }

            return true;
        }

        public void Log<TState>(LogLevel pLogLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            this.handle(pLogLevel, "LOGWRITER", "ts: "+Cramos.RealNow()+" id: " + eventId.ToString() + " message: " + formatter(state, exception));
        }

        public LogLevel getLogLevel()
        {
            return this.maxLogLevel;
        }

        public void setLogLevel(LogLevel pLogLevel)
        {
            this.maxLogLevel = pLogLevel;
        }

        public bool IsEnabled(LogLevel pLogLevel)
        {
            return (int)pLogLevel >= (int)this.maxLogLevel || pLogLevel == LogLevel.Trace;
        }

        public IDisposable BeginScope<TState>(TState state)
        {
            return null;
        }
    }
}
