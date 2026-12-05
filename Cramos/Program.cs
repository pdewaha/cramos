using CommandLine;
using Cramos.Commands;
using Cramos.Strategies.Models;
using Cramos.Strategies.Strategies;
using MathNet.Numerics;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Intrinsics.X86;
using System.Threading;
using System.Threading.Tasks;
using static Cramos.Cramos;
using static Cramos.MLDataSet;

namespace Cramos
{
    class Program
    {
        // Compile
        // z:\dev\Cramos\Relay>dotnet publish -c release -r ubuntu.16.04-x64 --self-contained
        // https://github.com/commandlineparser/commandline/wiki/planFinished

        //public static int DEBUG_RUNID = 0;
        
        
        
        public static int DEBUG_RUNID = 43494;  // scan
        
        
        //public static int DEBUG_RUNID = 43479; // import on m6e
        
        public static void Main(string[] pArgs)
        {
            var args = Utils.getFileConfiguration();

            Assembly.Load("Cramos.Strategies");

            if (Cramos.isVisualStudio())
            {
                var binary = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "Cramos.exe" : "Cramos");
                var folder = Environment.GetEnvironmentVariable("CRAMOS_FOLDER") ?? Directory.GetCurrentDirectory();

                var defaults = new List<string> { @"--binary=" + binary, @"--folder=" + folder, "--verbose=true" };
                var envDbHost = Environment.GetEnvironmentVariable("CRAMOS_DB_HOST");
                if (!string.IsNullOrWhiteSpace(envDbHost))
                    defaults.Add("--db=" + envDbHost);

                args = Utils.Merge(pArgs, defaults.ToArray());
            } else
                args = pArgs.Length > 0 ? pArgs : (args ?? Array.Empty<string>());


            var parser = new Parser(with =>
            {
                with.CaseInsensitiveEnumValues = true;
                with.CaseSensitive = false;
                with.HelpWriter = System.Console.Error;
            });


            //CommandLine.Parser.Default.Settings.CaseInsensitiveEnumValues = true;

            parser.ParseArguments<Options>(args).MapResult(o =>
            {
                if (string.IsNullOrWhiteSpace(o.folder))
                    o.folder = Environment.GetEnvironmentVariable("CRAMOS_FOLDER") ?? Directory.GetCurrentDirectory();

                if (string.IsNullOrWhiteSpace(o.binary))
                    o.binary = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "Cramos.exe" : "Cramos");

                return RunAsync(o);
            }, async e => await parseError(e));


        }
        static async Task parseError(IEnumerable<CommandLine.Error> pErrors)
        {
            Log.error("CRAMOS", "Commandline parse error");
            Environment.Exit((int)Exit.CODES.COMMANDLINE_PARSE_ERROR);
        }

        static async Task RunAsync(Options options)
        {

            if (options.mode != null)
            {

                switch (Utils.parseEnumAs<Cramos.MODE>(options.mode))
                {
/*
                    case Cramos.MODE.RELAY:
                        await StartCramos(new Relay(options));
                        break;
*/
                    case Cramos.MODE.CONSOLE:
                        await StartCramos(new Console(options));
                        break;

                    case Cramos.MODE.RUNNER:

                        options.runid = DEBUG_RUNID;
     
                        await StartCramos(new Runner(options));
                        break;

                    case Cramos.MODE.PLANNER:
                        await StartCramos(new Planner(options));
                        break;

                    case Cramos.MODE.NOTEBOOKS:
                        await StartCramos(new Notebooks(options));
                        break;
                }
            }
        }

        private static async Task StartCramos(Cramos pCramos)
        {

            try
            {
                Log.console("Cramos loading in version (" + pCramos.getVersion() + ") with build date"); ; // ("+ Assembly.GetExecutingAssembly().GetLinkerTime()+ ")");

                if (await pCramos.init() == false)
                    pCramos.exit(Exit.CODES.INIT_ERROR);


                //new Thread(async () =>
                //{
                try
                {
                    if (await pCramos.start() == false)
                        pCramos.exit(Exit.CODES.START_ERROR);
                }
                finally
                {                    
                }

            }
            catch (Exception e)
            {
                Log.error("MAIN", "Exception during cramos execution (" + e.Message + ")", e);
                pCramos.exit(Exit.CODES.START_ERROR);
            }
            finally
            {
                //     await pCramos.close();
            }
        }
    }
}
