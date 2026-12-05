using CommandLine;
using System;
using System.Collections.Generic;
using System.Text;

namespace Cramos
{
	public class Options
	{

        // DONE
        [Option("createdb", HelpText = "Create database", Default=false, Required = false)]
        public bool createdb { get; set; }

        // DONE
        [Option("command", HelpText = "Execute console command and exit", Required = false)]
		public string command { get; set; }

		// DONE
		[Option("mode", HelpText = "Run mode (relay, planner, runner, console)", Default ="console", Required = false)]
		public string mode { get; set; }

		[Option("assets", HelpText = "Assets to handle (BTC*, *)", Required=false)]
		public IEnumerable<string> assets { get; set; }

		[Option("verbose", HelpText = "Verbose log level", Default=false)]
		public bool? verbose { get; set; }
		// DB
		[Option("db", HelpText = "DB IP or hostname (overrides config/env)", Default = null)]
		public string db { get; set; }

        [Option("config", HelpText = "Path to INI/config file (overrides default search)", Required = false)]
        public string config { get; set; }

        [Option("launchandexit", HelpText = "Launch first command and exit", Required = false)]
        public bool launchandexit { get; set; }

        [Option("container", HelpText = "Logical owner of the process", Required = false, Hidden =true)]
        public string container { get; set; }

        [Option("label", HelpText = "Label of node (BTC_Scalper)")]
		public string label { get; set; }

		// DONE
		[Option("folder", HelpText = "Folder to store flat files (defaults to CRAMOS_FOLDER or current directory)", Required = false)]
		public string folder { get; set; }

		[Option("binary", HelpText = "Binary to execute cramos (defaults to current executable)", Required = false)]
		public string binary { get; set; }

		[Option("parms", HelpText = "Strategy options, e.g. --parms=profit:0.1,stop=10")]
		public string parms { get; set; }

		[Option("runid", Hidden = true,  HelpText = "Worker run id, used for technical purposes")]
		public long? runid { get; set; }

		[Option("env", HelpText = "Environment (PROD, LAB, TEST)", Default=null)]
		public Cramos.ENV? env { get; set; }

		[Option("capacity", HelpText = "Planner worker capacity", Default =10)]
		public int capacity { get; set; }


		[Option("designated", HelpText = "Planner only works on explicit designations", Default = false)]
		public bool designated { get; set; }

		[Option("noui", HelpText = "Dont use terminal ui", Default = false)]
		public bool noui { get; set; }

		public List<string> arguments { get; set; }

		public Cramos.ENV? getEnv()
        {
			return this.env;
        }

	

		public List<string> getArguments()
        {
			return this.arguments;
        }

		public AssetPolicy getAssetPolicy()
		{
			return new AssetPolicy( this.assets == null || this.assets.Count()==0 ? new List<string>() { "*" }  : new List<string>(this.assets));
        }

		public Params getStrategyParms()
        {
			return new Params();
        }

		public bool isVerbose()
		{
			return (this.verbose ?? false);
		}

	
	}
}
