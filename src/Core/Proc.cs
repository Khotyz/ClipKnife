using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ClipKnife.Core
{
    public class ProcResult { public int Code; public string Output; public string Error; public string Command; }

    public class JobContext
    {
        public volatile bool Cancelled, LowPriority;
        public Action<double, string> Progress = delegate { };
        public volatile string TimeLeft;
        Process current;
        readonly object gate = new object();

        public void Attach(Process p)
        {
            lock (gate) { current = p; if (Cancelled) Kill(p); }
        }

        public void Cancel()
        {
            lock (gate) { Cancelled = true; if (current != null) Kill(current); }
        }

        static void Kill(Process p) { try { if (!p.HasExited) p.Kill(); } catch (Exception logged) { Log.Error("Proc#1", logged); } }

        public void ThrowIfCancelled() { if (Cancelled) throw new OperationCanceledException(); }
    }

    public static class Proc
    {
        public static string Quote(string a)
        {
            if (a.Length > 0 && a.IndexOfAny(new[] { ' ', '\t', '"', '\'' }) < 0) return a;
            var sb = new StringBuilder("\"");
            int slashes = 0;
            foreach (char c in a)
            {
                if (c == '\\') { slashes++; continue; }
                if (c == '"') sb.Append('\\', slashes * 2 + 1);
                else sb.Append('\\', slashes);
                slashes = 0;
                sb.Append(c);
            }
            sb.Append('\\', slashes * 2).Append('"');
            return sb.ToString();
        }

        public static Process Start(string exe, IEnumerable<string> args, bool pipeInput = false)
        {
            var sb = new StringBuilder();
            foreach (var a in args) sb.Append(Quote(a)).Append(' ');
            var psi = new ProcessStartInfo(exe, sb.ToString())
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = pipeInput,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            return Process.Start(psi);
        }

        public static ProcResult Run(string exe, IEnumerable<string> args, int timeoutMs = 60000)
        {
            using (var p = Start(exe, args))
            {
                var o = p.StandardOutput.ReadToEndAsync();
                var e = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch (Exception logged) { Log.Error("Proc#2", logged); } p.WaitForExit(); }
                return new ProcResult { Code = p.ExitCode, Output = o.Result, Error = e.Result };
            }
        }

        public static ProcResult Encode(string ffmpeg, IEnumerable<string> args, double duration, string label, JobContext job, string logLevel = "error")
        {
            job.ThrowIfCancelled();
            var all = new List<string> { "-hide_banner", "-nostdin", "-loglevel", logLevel, "-nostats", "-progress", "pipe:1", "-y" };
            all.AddRange(args);
            using (var p = Start(ffmpeg, all))
            {
                job.Attach(p);
                if (job.LowPriority) { try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception logged) { Log.Error("Proc#priority", logged); } }
                var e = p.StandardError.ReadToEndAsync();
                string line;
                var eta = new EtaEstimator();
                var clock = Stopwatch.StartNew();
                job.TimeLeft = null;
                job.Progress(0, label);
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    if (line == "progress=end" && duration > 0) { job.TimeLeft = null; job.Progress(100, label); }
                    long us;
                    if (line.StartsWith("out_time_us=") && duration > 0 &&
                        long.TryParse(line.Substring(12), NumberStyles.Integer, CultureInfo.InvariantCulture, out us))
                    {
                        double done = Math.Max(0, us / 1000000.0);
                        double f = Math.Min(1, done / duration);
                        eta.Add(clock.Elapsed.TotalSeconds, done);
                        double left = eta.Remaining(duration);
                        job.TimeLeft = left < 0 ? null : EtaEstimator.Short(left);
                        job.Progress(f * 100, label);
                    }
                }
                p.WaitForExit();
                job.TimeLeft = null;
                job.ThrowIfCancelled();
                return new ProcResult { Code = p.ExitCode, Output = "", Error = e.Result, Command = Quote(ffmpeg) + " " + string.Join(" ", all.ConvertAll(Quote).ToArray()) };
            }
        }
    }
}
