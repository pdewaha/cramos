using Microsoft.CodeAnalysis.Emit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos.Commands
{
    public class cluster : Command
    {
        async public Task<bool> main()
        {
            Log.console("cluster show");
            Log.console("cluster progress");
            Log.console("cluster speed");
            Log.console("cluster send <text>");
            Log.console("cluster kill <runid>");
            Log.console("cluster restart");
            Log.console("cluster suspendtrading <symbol> <duration>");
            Log.console("cluster counters");

            return true;
        }

        async public Task<bool> suspendtrading(string pSymbol=null, string pDuration="5")
        {

            if (this.requestConfirm("Area you sure you want to suspend trading") == false)
                return true;

            var duration = int.Parse(pDuration);

       //     Konsole.info("Suspending trading due to user request for ("+duration+"s)");            

            long? asset = pSymbol != null && this.cramos.getAsset(pSymbol) != null ? this.cramos.getAsset(pSymbol).id : null;

            this.mod<Cluster>().requestTradingSuspension(asset, "User request", duration);

            return true;
        }

        async public Task<bool> speed(string[] pMessage)
        {
            var sql =string.Format(@"SELECT * FROM plan WHERE finished is null AND updated > now()- interval '{0} mins'", Settings.PLAN_UNFINISHED_TIMEOUT_MINS);

            var plans = this.db.Query<PlanData>(sql, new { });

            var speed = (plans.Count() > 0) ? plans.Select(x => x.getDPS()).Sum() : 0;

            Log.console("Current speed <"+speed.R(0)+" dp/s>");

            return true;
        }
        async public Task<bool> progress(string[] pMessage)
        {

            Log.console("###################", false, false);
            Log.console("Progress on cluster", false, false);
            Log.console("###################\n", false, false);


            var m = new Matrix(13);
            foreach (var update in await this.mod<Cluster>().getNodeDetails())
            {
                if (update.progress.HasValue == false)
                    continue;
                
                m.add("PlanID", update.planid.HasValue ? "[" + update.planid + "]" : "", -1);
                m.add("RID", "[" + update.runid + "]", -12);
                m.add("PROGRESS", update.progress.HasValue ? update.progress.Percent() : "", 9);
                m.add("LABEL", update.label ?? "", 15);
                m.add("MODE", update.runner);
                m.add("RUNTIME", Utils.TimeSpanToLiteral(Cramos.RealNow() - update.start).PadRight(8), 10);
                m.add("DESCRIPTION", update.description, update.description.Length);

            }

            m.printVertical();

            Log.console("\nDone..", true, false);

            return true;
        }

        async public Task<bool> show(string[] pMessage)
        {

            Log.console("###################", false, false);
            Log.console("Activity on cluster", false, false);
            Log.console("###################\n", false, false);


            var m = new Matrix(13);
            var details = await this.mod<Cluster>().getNodeDetails();

            foreach (var update in details) 
            {

                var isMe = update.runid == Cramos.get().getRunID();

                m.add("PlanID", update.planid.HasValue ? "[" + update.planid + "]" : "", -1);
                m.add("RID", "[" + update.runid + (isMe ? "*" : "") + "]", 12);                
                m.add("ProcessID", "[" + update.pid + "]", 15);
                m.add("PRGS",  update.progress.HasValue? update.progress.Percent() : "", 9);
                m.add("LABEL", update.label ?? "", 18);
                m.add("OWNER", update.container ?? "", 17);
                m.add("SERVER", update.machine ?? "");                
                m.add("MEM", Utils.memPretty(update.memusage));
                m.add("MODE", update.runner);
                m.add("VERSION", update.version.ToString(), 10);
                m.add("RUNTIME", Utils.TimeSpanToLiteral(Cramos.RealNow() - update.start).PadRight(8), -1);
                m.add("DESCRIPTION", update.description, update.description.Length);

            }

            m.printVertical();

            Log.console("\nCount: "+details.Count()+"\nDone..", true, false);

            return true;
        }
        async public Task<bool> counters()
        {
            var ids = (await this.mod<Cluster>().getNodeDetails()).Where(x => x.runid.HasValue).Select(x => x.runid.Value).ToList();

            if (ids.Count() == 0)
            {
                Log.console("No active runs found");
                return false;
            }

            var runs = this.db.Query<Run>("SELECT * FROM run WHERE id in (" + String.Join(",", ids.Select(x => x.ToString())) + ")");

            var m = new Matrix(6, false);

            var tmp = runs.Where(x=>x.counters!=null).SelectMany(x => x.counters.ToDictionary()).Where(x => x.Value != 0);
            var visibleKeys = tmp.Select(x=>x.Key).ToList();


            Log.console("");

            foreach (var run in runs)
            {
                if (run.counters == null)
                    continue;

                var plan = Plan.load(run.planid);

                if (plan == null)
                    continue;

                m.add("Type", "["+plan.data.tag+"]");
                m.add("ID", run.id.R());
                m.add("Server", plan.data.server ?? "any");

                foreach (var c in run.counters.ToDictionary())
                {
                    if (c.Value != 0 || visibleKeys.Contains(c.Key))
                        m.add(c.Key, c.Value != 0 ? c.Value.R(2, true) : "", visibleKeys.Max(x=>x.Length)+7);
                }

            }

            if (runs.Count() > 0)
                m.printHorizontal(x => Log.console(x), 20);
            else
                Log.console("No active runs found");

            return true;
        }



        async public Task<bool> exit(string pID=null)
        {
            this.mod<Cluster>().request(NodeUpdate.TYPE.KILL, pID);

            return true;
        }

        async public Task<bool> kill(string pID)
        {            
           
            this.mod<Cluster>().request(NodeUpdate.TYPE.KILL, pID);

            return true;
        }

        async public Task<bool> killkill(string pID)
        {

            this.mod<Cluster>().request(NodeUpdate.TYPE.KILL, pID);

            return true;
        }

        async public Task<bool> restart(string pID=null)
        {
            if (pID != null)
            {
                this.mod<Cluster>().request(NodeUpdate.TYPE.RESTART, pID);
            }
            else
            {
                if (this.requestConfirm("Are your sure to restart the cluster") == false)
                    return false;

                this.mod<Cluster>().request(NodeUpdate.TYPE.RESTART, null);
            }
             
            return true;
        }
         

        async public Task<bool> send(string[] pMessage)
        {
            Bus.notify(new BroadcastUpdate(Cramos.RealNow(), String.Join(" ", pMessage)));

            return true;
        }

    }
}
