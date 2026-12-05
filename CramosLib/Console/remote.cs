using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class remote : Command
    {
       
        async public Task _main(string pEnabled)
        {          
        }

        public override void help()
        {
            Log.console("remote command helps launch and steer a remote trading bot\n");

            Log.console("remote launch <Symbols>");
            Log.console("remote exit <Strategy|runid>");
            Log.console("remote close");
            Log.console("remote buy tradesize=<size>");
            Log.console("remote sell");
            Log.console("remote buyat tradesize=<size> price=<price>");
            Log.console("remote sellat");
            Log.console("remote wbuy tradesize=<size> takeprofit=<tp> stoploss=<sl> // ticks");
            Log.console("remote wsell tradesize=<size> takeprofit=<tp> stoploss=<sl> // ticks");
            Log.console("remote sl");
            Log.console("remote msl");
            Log.console("remote tp");
        }

        async public Task<bool> sl(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.STOPLOSS, pTokens);
        }

        async public Task<bool> debug(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.DEBUG, pTokens);
        }

        async public Task<bool> msl(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.MSTOPLOSS, pTokens);
        }

        async public Task<bool> tp(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.TAKEPROFIT, pTokens);
        }

        async public Task<bool> exit(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.EXIT, pTokens);
        }            

        async public Task<bool> closeLong(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.CLOSELONG, pTokens);
        }

        async public Task<bool> openlongat(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.OPENLONGAT, pTokens);
        }

        async public Task<bool> openlong(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.OPENLONG, pTokens);
        }
        async public Task<bool> closelongat(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.CLOSELONGAT, pTokens);
        }



        async public Task<bool> closeShort(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.CLOSESHORT, pTokens);
        }

        async public Task<bool> openShortat(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.OPENSHORTAT, pTokens);
        }

        async public Task<bool> openShort(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.OPENSHORT, pTokens);
        }
        async public Task<bool> closeShortat(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.CLOSESHORTAT, pTokens);
        }

        async public Task<bool> wlong(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.WLONG, pTokens);
        }

        async public Task<bool> wshort(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.WSHORT, pTokens);
        }
         
        async public Task<bool> log(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.LOG, pTokens);


        }
        async public Task<bool> reset(string[] pTokens)
        {
            return spawnCommand(BotUpdate.TYPE.RESET, pTokens);
        }

        
        private bool spawnCommand(BotUpdate.TYPE pType, string[] pTokens)
        {
            var update = this.parsePosition(pType, pTokens);
            if (update != null)
            {
                if (this.requestConfirm("Submit order", update.parms) == false)
                    return false;

                Log.console("(" + pType + ") order sent");

                Bus.notify(update);
            }

            return true;
        }

        private BotUpdate parsePosition(BotUpdate.TYPE pTYPE, string[] pTokens)
        {
            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return null;
            }

            return new BotUpdate(pTYPE, parms);
        }

        async public Task<bool> launch(string[] pTokens)
        {
            var parms = this.getParms(pTokens);
            if (parms == null)
            {
                Log.console("Aborted..");
                return true;
            }

            parms.strategy = nameof(NullStrategy);
            parms.budget = parms.budget > 0 ? parms.budget : 100;
            parms.logfile = "remoteTrader.log";
            parms.logging = true;

            this.Assert(parms.workitems == null || parms.workitems.Length == 0, "No assets specified");

            if (this.requestConfirm("Launch bot", parms) == false)
                return true;

            return Trader.spawn(parms).start();
        }

    }
}
