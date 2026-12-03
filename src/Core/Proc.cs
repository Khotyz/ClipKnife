using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ClipKnife.Core
{
    public class ProcResult { public int Code; public string Output; public string Error; }

    /// <summary>Cancellation and progress state shared between the UI and a running job.</summary>
    public class JobContext
    {
        public volatile bool Cancelled;
        public Action<double, string> Progress = delegate { };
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

        static void Kill(Process p) { try { if (!p.HasExited) p.Kill(); } catch (Exception) { } }

        public void ThrowIfCancelled() { if (Cancelled) throw new OperationCanceledException(); }
    }

    /// <summary>Runs ffmpeg/ffprobe without a console window.</summary>
    public static class Proc
    {
        /// <summary>Quotes one argument following the Windows CommandLineToArgvW rules.</summary>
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
                if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch (Exception) { } p.WaitForExit(); }
                return new ProcResult { Code = p.ExitCode, Output = o.Result, Error = e.Result };
            }
        }

        /// <summary>Runs an ffmpeg encode, reporting progress from "-progress pipe:1".</summary>
        public static ProcResult Encode(string ffmpeg, IEnumerable<string> args, double duration, string label, JobContext job)
        {
            job.ThrowIfCancelled();
            var all = new List<string> { "-hide_banner", "-nostdin", "-loglevel", "error", "-nostats", "-progress", "pipe:1", "-y" };
            all.AddRange(args);
            using (var p = Start(ffmpeg, all))
            {
                job.Attach(p);
                var e = p.StandardError.ReadToEndAsync();
                string line;
                job.Progress(0, label);
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    long us;
                    if (line.StartsWith("out_time_us=") && duration > 0 &&
                        long.TryParse(line.Substring(12), NumberStyles.Integer, CultureInfo.InvariantCulture, out us))
                    {
                        double f = Math.Max(0, Math.Min(1, us / 1000000.0 / duration));
                        job.Progress(f * 100, label);
                    }
                }
                p.WaitForExit();
                job.ThrowIfCancelled();
                return new ProcResult { Code = p.ExitCode, Output = "", Error = e.Result };
            }
        }
    }
}
