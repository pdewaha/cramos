using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cramos
{
    public static class CmdLine
    {

        public static Process startProcessWithOutput(string command, List<string> pArgs, Action<string> pLogOutput = null, Action<string> pLogError = null, bool pUseShellToExecute=false)
        {

            //Log.file("processes", "Starting process (" + command + " " + args + ")");

            Process p = new Process();

            var commandLine = command + " " + String.Join(' ', pArgs);

            Log.audit("PROCESSES", "Executing: " + commandLine);

            var args = pArgs;

            if (command.Contains(" "))
            {
                var parts = command.Split(" ");
                command = parts[0];

                args = parts.Skip(1).ToList();
                args.AddRange(pArgs);
            }

            p.StartInfo = new ProcessStartInfo(command, args);
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.RedirectStandardError = true;
            p.StartInfo.UseShellExecute = pUseShellToExecute;

            if (pLogOutput != null)
            {
                p.OutputDataReceived += (s, a) =>
                {
                    if (!String.IsNullOrEmpty(a.Data))
                    {
                        pLogOutput(a.Data);
                    }
                };
            }

            if (pLogError != null)
            {
                //p.StartInfo.CreateNoWindow = !showWindow;
                p.ErrorDataReceived += (s, a) =>
                {
                    if (!String.IsNullOrEmpty(a.Data))
                        pLogError(a.Data);
                };
            }


            p.Start();

            if (pLogError != null)
                p.BeginErrorReadLine();

            if (pLogOutput != null)
                p.BeginOutputReadLine();

            return p;
        }
    }
}
