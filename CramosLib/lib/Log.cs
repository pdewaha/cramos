using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;

namespace Cramos
{    
    public static class Log
    {
        private static StreamWriter logFile;
        private static int exceptionsCount;
        private static bool SHOW_VIRTUAL_CLOCK = true;
        public static bool tsDeltaMode = false;
        private static DateTimeOffset? last;

        public static int getExceptionsCount()
        {
            return exceptionsCount;
        }

        public static Action<LogLevel, string, string, string> handler;    

        public static void error(String tag, String message)
        {
            if (handler!=null)
                handler(LogLevel.Error, tag, message, null);
        }

        public static void error(String tag, String message, Exception e)
        {
            if (e != null)
                exceptionsCount++;

            if (e != null)
                message += "\t("+e.StackTrace.Split('\n').First()+")";

            var ex = e.Message + "\n" + e.StackTrace.ToString();

            if (handler != null)
            {
                handler(LogLevel.Error, tag, message, "Exception: " + ex);
            }
            else
                Log.console("ERROR> [" + tag + "]: " + message + "\n" + ex);

        }

        public static void trace(String tag, String message)
        {
            if (handler != null)
                handler(LogLevel.Trace, tag, getPrefix() + message, null);
        }

        public static void file(String pFile, String message, LogLevel pLevel = LogLevel.Information)
        {

            Log.info(pFile, message);
/*
            if (handler != null)
                handler(pLevel, pFile, message, null);
*/
            try
            {
                var file = Cramos.get().mod<Storage>().getLogFile(pFile);
                file.WriteLine(message);
                file.Flush();
            } catch (Exception e)
            {

            }
        }

        public static void breach(string pMessage)
        {
            var detail = "";

            if (Cramos.get() is Runner)
            {
                var run = (Cramos.get() as Runner).getRun();
                detail += "|"+run.id+"|" + run.runtype;
            } else
                detail += "| " + Cramos.get().GetType().Name;

            var message = Cramos.RealNow().ms() + detail + "> " + pMessage;

            Log.file("breach.log", message, LogLevel.Error);
        }

        public static void audit(String tag, String message)
        {
            if (handler != null)
                handler(LogLevel.Debug, tag, message, null);

            try
            {
                Log.file(Settings.AUDIT_LOG, Cramos.RealNow().ms() + "|"+tag+"> " + message);
            } catch (Exception e) { }

        }

        public static void info(String tag, String message)
        {
            if (handler != null)
                handler(LogLevel.Information, tag, getPrefix()+message, null);
        }

        private static string getPrefix(DateTimeOffset? pTS=null)
        {

            if (SHOW_VIRTUAL_CLOCK==false)
                return "";
            var showThread = true;

            var when =  (pTS.HasValue ? pTS.Value : Cramos.Now());

            if (tsDeltaMode)
            {
                if (last.HasValue == false)
                {
                    last = when;
                    return Thread.CurrentThread.ManagedThreadId+"| 0".PadLeft(6) + " > ";
                }
                
                var delta = when - last.Value;

                last = when;

                return Thread.CurrentThread.ManagedThreadId + "| "+(delta.TotalMilliseconds).ToString().PadLeft(6)+" > ";
            }
             
            return (showThread ? Thread.CurrentThread.ManagedThreadId + "| " : "")+when.ms()+ "> ";
        }

        public static void console(String message, bool pNewLine = true, bool pPrefix=false, DateTimeOffset? pTS=null)
        {

            var prefix = ""; // pPrefix ? Cramos.get().getOptions().getEnv().ToString() + "> " : "";

            prefix = pPrefix? getPrefix(pTS) : "";

            if (prefix.Length > 0)
            {           
//                Konsole.info(prefix.LogPad());
            }


            if (message == null && pNewLine)
                Konsole.info("");
            else
                Konsole.info(prefix + message + (pNewLine ? "\n" : ""));
        }


        public static void warning(String tag, String message)
        {
            if (handler != null)
                handler(LogLevel.Warning, tag, getPrefix() + message, null);
        }

        public static void client(String message, String pPayload = null)
        {
            if (SimExchange.DEBUG || Timeline.DEBUG)
                debug("CLIENT", message, pPayload);
            return;

            if (handler != null)
                handler(LogLevel.Debug, "Client", Thread.CurrentThread.ManagedThreadId + "| 0".PadLeft(6) + "CLIEN "+Cramos.Now().sms()+"| "+message, null);
        }

        public static void exch(String message, String pPayload = null)
        {
            if (SimExchange.DEBUG)
                debug("EXCH", message, pPayload);
            return;

            if (handler != null)
                handler(LogLevel.Debug, "Exchange", Thread.CurrentThread.ManagedThreadId + "| 0".PadLeft(6) + "EXCHG "+SimExchange.sms()+"| "+message, null);
#if !RELEASE
#endif
        }

        public static void debug(String tag, String message, String pPayload=null)
        {

            if (handler != null)
                handler(LogLevel.Debug, tag, getPrefix() + message, pPayload);
#if !RELEASE
#endif
        }

        public static void dump (Object pObject)
        {
            Konsole.info(JsonConvert.SerializeObject(pObject));
        }

    }
}
