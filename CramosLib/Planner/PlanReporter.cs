using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public class PlanReporter
    {

        public void report(Plan pPlan, PlanData pData)
        {
            try
            {
                if (pData.context.report == null)
                {
                    Log.warning("PLANREPORTER", "No reporting method defined");
                    return;
                }

                var errors = pData?.result?.errors == null || pData?.result?.errors.Count()==0 ? null : String.Join("\n", pData.result.errors);
                var messages = pData?.result?.messages == null || pData?.result?.messages.Count() == 0 ? null : String.Join("\n", pData.result.messages);

                var output = "Plan started ("+pData.created.R()+") ended ("+pData.finished+") with ("+pData.datapoints.R()+") datapoints\n\n";
                output += "Total runtime "+Utils.TimeSpanToLiteral((pData.finished-pData.created))+"\n\n";
                 
                output += "Variables:\n"+pData.context.dumpContext(true, false)+"\n\n";

                if (errors == null)
                    output += "[No errors detected]\n\n\n";
                else
                    output += "***** HAVE ERRORS  ******\n"+errors+"\n***************************************\n\n";

                if (messages == null)
                    output += "[No messages detected]\n\n\n";
                else
                    output += "Conclusions:\n" + messages + "\n\n";

                 
                switch (pData.context.report.ToLower().Trim())
                {
                    case "mail":

                        var subject = pPlan.ToString() + " "+(errors == null ? "SUCCESS" : "FAILED");

                        Utils.sendMail(Cramos.get().config.TargetMail, subject, output);

                        return;

                    default:
                        Log.warning("PLANREPORTER", "Unknown report method (" + pData.context.report + ")");
                        return;
                }

            }
            catch (Exception e)
            {
                Log.error("PLANREPORTER", "Exception during report with (" + e.Message + ")");
            }
        }

    }
}
