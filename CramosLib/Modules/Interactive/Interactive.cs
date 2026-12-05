using Dapper;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cramos
{
    public class Interactive : Module, IAutoCompleteHandler
    {
        private Action<string> output;
        private string subscribedAsset;
        private Dictionary<string, List<string>> autocompleteLookup;
        public bool confirmCommand;
        private int? pointer = null;
        private string lastCommand;
        private List<string> history;
        private Dictionary<string,string> macros;
        private static Dictionary<string, string> shortcuts = new Dictionary<string, string>()
        {
            { "s", "cluster show"},
            { "r", "show counters"},
            { "c", "clear"},

//            { "d", "log debug"},
          //  { "m", "log info"},
            { "id", "tools id"},

        };

        private static Dictionary<int, string> funcKeys = new Dictionary<int, string>()
        {

            //F1-F4 not working putty
            { 1, "clear"},
            { 2, "cluster show"},
            { 3, "cluster counters"},
            { 4, "debug connections"},
            
            { 5, "plan simulator start=-10 strategy=TestStrategy budget=500 tradesize=10 verbose=false DOT*"},
            { 6, "plan simulator start=-356 strategy=TestStrategy budget=500 tradesize=10 verbose=false DOT*"},


            { 8, "debug wire"},

            { 9, "mute"},
            { 10, "cluster restart"},
            { 11, "cluster exit"},
            { 12, "exit"},
        };

        public char[] Separators
        {
            get { return new char[] { ' ' }; }
            set { }
        }

        public Interactive(Cramos pCramos, Action<string> pOutput) : base(pCramos)
        {
            this.output = pOutput;
            this.history = new List<string>();
        }

        async public Task<bool> executeFuncKey(int pFKey)
        {
            if (funcKeys.ContainsKey(pFKey) == false || funcKeys[pFKey] == null || funcKeys[pFKey].Length==0)
                return false;

            Konsole.info("Executing: " + funcKeys[pFKey]+"\n\n");

            return await this.accept(funcKeys[pFKey]);
        }


        async public override Task<bool> init()
        {

            this.macros = await this.getMacros();

            this.autocompleteLookup = new Dictionary<string, List<string>>();

            var klasses = Utils.getClassesFor<Commands.Command>();
            foreach (var klass in klasses)
                this.autocompleteLookup.Add(klass.Name, klass.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(x => x.Name).ToList());

            var result = new List<string>();
            foreach (var item in this.autocompleteLookup)
                foreach (var subimte in item.Value)
                    result.Add(item.Key + " " + subimte);

            //------------------------------------------------------


            var commands = new List<string>();
            var dbBroken = false;

            if (this.cramos.getRunMode() != Cramos.MODE.RUNNER)
            {
                string command = "";

                try
                {
                    var listing = this.db.Query("SELECT command FROM console ORDER BY created DESC LIMIT 50");

                    if (listing != null && listing.Count() > 0)
                        this.history.AddRange(listing.Select(x => (string)x.command).Where(x => x != null && x.Length > 0).Distinct().Reverse().ToList());
                }
                catch (Exception ex)
                {
                    dbBroken = true;
                }

            }

            return true;
        }

        public string[] GetSuggestions(string text, int index)
        {
            return new string[0];

            var tokens = text.Split(" ");

            if (tokens.Length == 0)
                return this.autocompleteLookup.Keys.ToArray();

            if (tokens.Length == 1)
            {
                if (this.autocompleteLookup.ContainsKey(tokens[0]))
                    return this.autocompleteLookup[tokens[0]].ToArray();
                else
                    return this.autocompleteLookup.Keys.Where(x => x.ToLower().StartsWith(text.ToLower())).ToArray();
            }

            if (tokens.Length == 2)
            {
                if (this.autocompleteLookup.ContainsKey(tokens[0]) == false)
                    return new string[0];


                return this.autocompleteLookup[tokens[0]].Where(x => x.ToLower().StartsWith(tokens[1].ToLower())).ToArray();
            }

            if (tokens.Length > 2)
            {
                var last = tokens.Last();
                var propositions = typeof(Job).GetProperties().Select(x => x.Name);

                if (last.Length == 0)
                    return propositions.ToArray();

                return propositions.Where(x => x.ToLower().StartsWith(last.ToLower())).ToArray();
            }

            return new string[0];
        }
        
        /*

        public bool requestConfirmation(string pMessage)
        {
            return true;
            if (this.confirmCommand == false)
                return true;

            Log.console(pMessage != null ? pMessage + " (y/n): " : "Please confirm action (y/n): ", false);

            ConsoleKeyInfo key;

            do
            {
                key = System.Console.ReadKey();

            } while (key.KeyChar != 'y' && key.KeyChar != 'Y' && key.KeyChar != 'n' && key.KeyChar != 'N' && key.Key != ConsoleKey.Escape && key.Key != ConsoleKey.Enter);

            Log.console("", true, false);

            return (key.KeyChar == 'y' || key.KeyChar == 'Y' || key.Key == ConsoleKey.Enter);
        }*/



        public List<string> getHistory()
        {
            return this.history;
        }

        public void resetHistoryPointer()
        {
            this.pointer = null;
        }

        public string moveHistoryItemUp()
        {

            if (this.pointer.HasValue == false)
                this.pointer = this.history.Count();

            this.pointer = Math.Max(this.pointer.Value - 1, 0);

            return this.history.Count() > 0 && this.pointer >= 0 ? this.history[this.pointer.Value] : "";
        }

        public string moveHistoryItemDown()
        {
            if (this.pointer.HasValue == false)
                return "";

            this.pointer = Math.Min(this.pointer.Value + 1, this.history.Count());

            return this.history.Count() > 0 && this.pointer < this.history.Count() ? this.history[this.pointer.Value] : "";
        }

        

        async private Task<bool> handleMacroCommand(string pCommand)
        {
            var index = pCommand.IndexOf('=');

            if (index < 0)
                return false;

            var key = pCommand.Substring(4, index-4).Trim();
            var command = pCommand.Substring(index + 1).Trim();

            if (command.Length == 0)
            {            

                return false;
            }

            await this.updateMacros(key, command);

            return true;
        }

            async private Task<bool> clearMacros()
        {
            this.db.execute("DELETE from macros");

            return true;
        }

        async private Task<Dictionary<string,string>> getMacros()
        {
            var res = this.db.Query("SELECT * FROM macros ORDER BY key");

            var output = new Dictionary<string, string>();

            foreach (var item in res)
                output.Add(item.key, item.command);

            return output;
        }

        async private Task<bool> updateMacros(string pKey, string pCommand)
        {
            this.db.execute("DELETE from macros WHERE key=@key", new { key = pKey });
            this.db.execute("INSERT into macros VALUES (@key, now(), @cmd)", new { key = pKey, cmd = pCommand });

            return true;
        }


        async public Task<bool> accept(string pCommand)
        {

            if (await this.prepareCommand(pCommand) == false)
            {
         //       filterCommand(pCommand);
            }
            else
            {
                this.lastCommand = pCommand; ;
                var dbBroken = false;
                if (dbBroken == false)
                {
                    if ((history.Count() < 2 || this.history.SkipLast(1).Last() != pCommand))
                    {
                        this.db.execute("INSERT into console VALUES (now(), @mode, @command)", new { mode = this.cramos.getRunMode().ToString(), command = pCommand });
                        if (this.history.Count() == 0 || this.history.Last().ToLower().Trim() != pCommand.ToLower().Trim())
                            this.history.Add(pCommand);

                    }
                    else
                        filterLast(pCommand);
                }
            }

            this.pointer = this.history.Count();


            if (this.cramos.getOptions().launchandexit)
                this.cramos.exit(Exit.CODES.OK, "LaunchAndExit");

            return true;
        }/*

        private void filterCommand(string pCommand)
        {
            this.history = this.history.Where(x => x != pCommand).Distinct().ToList();
            /*
            ReadLine.ClearHistory();

            if (history.Count() > 0)
                ReadLine.AddHistory(history.Distinct().ToArray());

        }*/

        private void filterLast(string pCommand)
        {
            if (this.history.Count() == 0)
                return;

            this.history = this.history.Where(x => x != pCommand).SkipLast(1).Distinct().ToList();
        }

        async public Task<bool> prepareCommand(string pCommand, bool pConfirmCommand = true)
        {
            this.confirmCommand = pConfirmCommand;

            if (pCommand == null || pCommand.Length == 0)
            {
                Log.console("", false, false);
                return true;
            }

            var command = shortcuts.ContainsKey(pCommand.ToLower()) ? shortcuts[pCommand.ToLower()] : pCommand;


            if (this.macros.ContainsKey(command))
            {
                Log.console("Expanding macro ("+command+")");
                command = this.macros[command];
            }

            if (command.ToLower().StartsWith("set") && command.Contains('='))
            {
                var res = await this.handleMacroCommand(pCommand);

                if (res == false)
                    Log.console("Failed..");
                else
                {
                    Log.console("Done..");
                    this.macros = await this.getMacros();
                }

                return true;
            }

            if (command.ToLower() == "clear macros")
            {
                this.clearMacros();

                this.macros.Clear();
                Log.console("Done..");

                return true;
            }
            
            if (command.ToLower() == "replay")
            {
                if (this.lastCommand != null)
                    command = this.lastCommand;          
            }

            if (command.ToLower() == "last")
            {

                
                Log.console("\n" + (this.lastCommand ?? "No last command")+"\n");


                return false;
            }

            if (command.ToLower() == "show macros")
            {

                foreach (var item in this.macros)
                    Log.console(item.Key.PadRight(22) + " " + item.Value);

                Log.console("\nCount: " + this.macros.Count());

                
                return true;
            }

            if (command.ToLower() == "mute")
            {
                if (this.cramos.isMute())
                {
                    Log.console("Unmuting");
                    this.cramos.setMute(false);
                }
                else
                {
                    Log.console("Muting");
                    this.cramos.setMute(true);
                }

                return true;
            }

            if (command.ToLower() == "ping")
            {
                Konsole.info("pong");
                return true;
            }

            if (command.ToLower() == "exit" || command.ToLower() == "quit")
            {
                this.cramos.exit(Exit.CODES.OK, "By user request");
                return true;
            }

            if (command.ToLower() == "restart")
            {
                this.cramos.exit(Exit.CODES.RESTART, "Restart on user request");
                return true;
            }

            if (command.ToLower() == "who" || command.ToLower()=="whoami")
            {
                Log.console(this.cramos.getRunMode()+" ["+ this.cramos.getMachine() + "]: "+this.cramos.getDescription());
                return true;
            }

                if (command.ToLower() == "help")
            {
                /*
                var matrix = new Matrix();

                foreach (var item in this.autocompleteLookup)
                    foreach (var commands in item.Value)
                        matrix.add(item.Key, commands);

                matrix.printHorizontal(x => Log.console(x, false));
                */

                foreach (var k in funcKeys)
                    Log.console(("F"+k.Key).PadRight(10)+k.Value, true, false);

                Log.console("\nCommands: "+ this.autocompleteLookup.Keys.limit(999), true, false);

                return true;
            }

            if (command == "clear history")
            {
                //    ReadLine.ClearHistory();
                this.history.Clear();

                return true;
            }

            if (command == "show history")
            {
                foreach (var item in this.history)
                    Log.console(item);

                return true;
            }

            var split = command.Trim().Split(" ");

            if (split == null || split.Length == 0)
                return false;

            var tokens = new List<string>(split);

            try
            {
                /*  if (Utils.classExists<Commands.Command>(split[0], "Commands") == false) {
                      Log.console("Not found");
                      return false;
                  }*/


                var secondLevelHit = this.autocompleteLookup.SelectMany(x => x.Value).Where(x => x == split[0].ToLower());

                if (this.autocompleteLookup.ContainsKey(split[0].ToLower()) == false && secondLevelHit.Count() == 1)
                {
                    var newSplit = new string[split.Length + 1];
                    Array.Copy(split, 0, newSplit, 1, split.Length);
                    split = newSplit;

                    foreach (var item in this.autocompleteLookup)
                    {
                        if (item.Value!=null && item.Value.Contains(split[1].ToLower()))
                            split[0] = item.Key;
                    }
                }

                if (this.autocompleteLookup.ContainsKey(split[0].ToLower()) == false)
                {
                    Log.console("Command not found");
                    return false;
                }

                var handler = Utils.getInstance<Commands.Command>(split[0].ToLower(), "Commands");

                if (handler == null)
                {
                    Log.console("Command not found");
                    return false;
                }

                handler.init(this.cramos);

                var method = (split.Count() == 1) ? "main" : split[1].ToLower();

                var cmd = handler.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance);


                tokens = new List<string>(split);

                if (cmd == null)
                {
                    Log.console("Command not found");
                    return false;
                }
                else
                {
                    // Log.console("Invoking " + handler.GetType().Name + "..");

          

                    var parms = tokens.Count > 2 ? tokens.Skip(2).ToList() : new List<string>();
                    var total = cmd.GetParameters().Count();
                    var needed = cmd.GetParameters().Where(x => x.IsOptional == false).Count();

                    if (needed == 1 && cmd.GetParameters().First().ParameterType.IsArray && cmd.GetParameters().First().ParameterType.GetElementType().Equals(typeof(string)))
                    {
                        return await this.executeCommand(cmd, handler, new object[] { parms.ToArray() });
                    }

                    if (needed > parms.Count() || parms.Count() > total)
                    {
                        Log.console("\nWrong usage");

                        cmd = handler.GetType().GetMethod("help", BindingFlags.Public | BindingFlags.Instance);
                        cmd.Invoke(handler, new object[0]);
                        return false;
                    }

                    for (var i = parms.Count(); i < total; i++)
                        parms.Add((string)cmd.GetParameters()[i].DefaultValue);

                    return await this.executeCommand(cmd, handler, parms.ToArray());
                }

            }
            catch (Fail e)
            {
                Log.console(e.Message);
            }
            catch (Exception e)
            {
                Log.error("INTERACTIVE", "Error executing (" + command + ")", e);
            }
            finally
            {
                // Log.console("Ready..", true, false);
            }

            return true;
        }

        private async Task<bool> executeCommand(MethodInfo? pCommand, Commands.Command pHandler, object[] pParms)
        {

            LogLevel loglevel = this.cramos.mod<Logger>().getLogLevel();

            var c = crono.start("CommandStopWatch");

            try
            {
                 
                if (pCommand.Name.ToLower() == "howto")
                {
                    var text = pCommand.Invoke(pHandler, pParms);

                    if (text != null)                    
                        Log.console((string)text);
                    

                    return true;
                }

                if (pCommand.Name.ToLower() == "help")
                {
                    pCommand.Invoke(pHandler, pParms);
                    return true;
                }

                return await (Task<bool>)pCommand.Invoke(pHandler, pParms);

            }
            finally
            {
                var runtime = c.getRuntime();

                if (runtime.TotalSeconds > 2)
                    Log.console(Utils.TimeToPretty(runtime, true, false));


                //Log.console("\n", true, false);
            }

            return false;
        }

    }
}

