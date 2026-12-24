using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using ClipKnife.Core;

[assembly: AssemblyTitle("ClipKnife.Cli")]
[assembly: AssemblyProduct("ClipKnife")]
[assembly: AssemblyDescription("ClipKnife command line")]
[assembly: AssemblyVersion(BuildInfo.Version + ".0")]
[assembly: AssemblyFileVersion(BuildInfo.Version + ".0")]

namespace ClipKnife.Cli
{
    static class Program
    {
        const int Ok = 0, BadArguments = 1, Failed = 2, Cancelled = 3;

        static readonly Dictionary<string, string> tools = new Dictionary<string, string>
        {
            { "compress", "Compress" }, { "vertical", "Vertical" }, { "trim", "Trim" }, { "crop", "Crop" }, { "gif", "Gif" },
            { "audio", "Audio" }, { "convert", "Convert" }, { "adjust", "Adjust" }, { "merge", "Merge" }
        };

        static readonly Dictionary<string, string> allowed = new Dictionary<string, string>
        {
            { "compress", "max-size unit codec container no-autoscale" },
            { "vertical", "zoom offset-x offset-y blur black sample codec qp" },
            { "trim", "start end precise codec qp" },
            { "crop", "x y width height aspect codec qp container" },
            { "gif", "start end length width fps" },
            { "audio", "format normalize denoise" },
            { "convert", "container reencode codec qp max-res max-fps" },
            { "adjust", "speed rotate mirror mute normalize denoise remove-silence fade-in fade-out codec qp" },
            { "merge", "codec qp container" }
        };

        static readonly List<string> switches = new List<string> { "software", "quiet", "black", "sample", "precise", "reencode", "mirror", "mute", "normalize", "denoise", "remove-silence", "no-autoscale" };

        class BadArgs : Exception { public BadArgs(string message) : base(message) { } }

        class Arguments
        {
            public List<string> Inputs = new List<string>();
            public string Output, Preset, Encoder;
            public bool Software, Quiet;
            public Dictionary<string, string> Flags = new Dictionary<string, string>();
        }

        static int Main(string[] argv)
        {
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch (Exception logged) { Log.Error("Program#1", logged); }
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            var settings = Settings.Load(appDir);
            Strings.Language = Strings.Valid((settings.Language ?? Strings.Detect(CultureInfo.CurrentUICulture.Name)));
            var ctx = new JobContext();
            Console.CancelKeyPress += (s, e) => { e.Cancel = true; ctx.Cancel(); };
            try
            {
                if (argv.Length == 0) { Console.Error.WriteLine(Strings.Get("cli_usage")); return BadArguments; }
                string command = argv[0].ToLowerInvariant();
                if (command == "help" || command == "--help" || command == "-h") { Console.WriteLine(Strings.Get("cli_usage")); return Ok; }
                if (command == "version" || command == "--version") { Console.WriteLine(BuildInfo.Version); return Ok; }
                if (command != "probe" && !tools.ContainsKey(command)) throw new BadArgs(Strings.Get("cli_unknown_command", argv[0]));
                var args = Read(command, argv);
                if (args.Inputs.Count == 0) throw new BadArgs(Strings.Get("cli_need_input"));
                if (command == "probe") return Probe(appDir, args);
                return Run(appDir, settings, command, args, ctx);
            }
            catch (BadArgs ex) { Console.Error.WriteLine(ex.Message); return BadArguments; }
            catch (OperationCanceledException) { return Stopped(); }
            catch (UserError ex)
            {
                if (WasCancelled(ctx)) return Stopped();
                Console.Error.WriteLine(Strings.Get(ex.Message) + (string.IsNullOrEmpty(ex.Detail) ? "" : "\n" + ex.Detail));
                return ex.Message == "err_ffmpeg" || ex.Message == "err_too_small" ? Failed : BadArguments;
            }
            catch (Exception ex)
            {
                if (WasCancelled(ctx)) return Stopped();
                Console.Error.WriteLine(ex.Message);
                return ex is ArgumentException || ex is NotSupportedException ? BadArguments : Failed;
            }
        }

        static bool WasCancelled(JobContext ctx)
        {
            if (!ctx.Cancelled) Thread.Sleep(200);
            return ctx.Cancelled;
        }

        static int Stopped()
        {
            Console.Error.WriteLine(Strings.Get("st_cancelled"));
            return Cancelled;
        }

        static Arguments Read(string command, string[] argv)
        {
            var result = new Arguments();
            var valid = command == "probe" ? new string[0] : allowed[command].Split(' ');
            for (int i = 1; i < argv.Length; i++)
            {
                string flag = argv[i];
                string name = flag == "-i" ? "input" : flag == "-o" ? "output" : flag.StartsWith("--") ? flag.Substring(2) : null;
                bool common = name == "input" || name == "output" || name == "quiet" || (command != "probe" && (name == "software" || name == "preset" || name == "encoder"));
                if (name == null || (!common && Array.IndexOf(valid, name) < 0)) throw new BadArgs(Strings.Get("cli_unknown_flag", flag));
                string value = "1";
                if (!switches.Contains(name))
                {
                    if (i + 1 >= argv.Length) throw new BadArgs(Strings.Get("cli_missing_value", flag));
                    value = argv[++i];
                    if (value.Length == 0) throw new BadArgs(Strings.Get("cli_missing_value", flag));
                }
                if (name == "input") result.Inputs.Add(value);
                else if (name == "output") result.Output = value;
                else if (name == "preset") result.Preset = value;
                else if (name == "software") result.Software = true;
                else if (name == "encoder")
                {
                    if (!Encoders.ValidPreference(value)) throw new BadArgs(Strings.Get("err_option", "encoder"));
                    result.Encoder = value.ToLowerInvariant();
                }
                else if (name == "quiet") result.Quiet = true;
                else result.Flags[name] = value;
            }
            return result;
        }

        static FFmpegSetup Tools(string appDir)
        {
            var ff = FFmpegSetup.Locate(appDir);
            if (!ff.Found) throw new InvalidOperationException(Strings.Get("cli_ff_missing"));
            return ff;
        }

        static int Probe(string appDir, Arguments args)
        {
            if (args.Inputs.Count != 1) throw new UserError("err_one_input");
            var info = JobSpec.Probe(Tools(appDir), args.Inputs[0]);
            string json = new JavaScriptSerializer().Serialize(info.ToDictionary());
            if (args.Output != null) File.WriteAllText(args.Output, json, new UTF8Encoding(false));
            else Console.WriteLine(json);
            return Ok;
        }

        static JobSpec Spec(Settings settings, string command, Arguments args)
        {
            var spec = new JobSpec { Tool = tools[command], Inputs = args.Inputs };
            if (command != "merge" && args.Inputs.Count != 1) throw new UserError("err_one_input");
            if (args.Preset != null)
            {
                var values = new Presets(settings.Folder).Get(spec.Tool, args.Preset);
                if (values == null) throw new BadArgs(Strings.Get("cli_no_preset", args.Preset));
                Presets.Apply(spec, values);
            }
            var flags = args.Flags;
            bool hasContainer = allowed[command].Contains("container");
            if (command == "crop" && !flags.ContainsKey("aspect") && !flags.ContainsKey("width") && !flags.ContainsKey("height")) throw new UserError("err_option", "--width --height --aspect");
            if (hasContainer && args.Output != null)
            {
                string ext = Path.GetExtension(args.Output).TrimStart('.').ToLowerInvariant();
                if (ext == "mp4" || ext == "mkv" || (ext == "mov" && command == "convert")) spec.Set("container", ext);
            }
            if (flags.ContainsKey("container"))
            {
                string c = flags["container"].ToLowerInvariant();
                if (c != "mp4" && c != "mkv") throw new UserError("err_option", "--container");
                if (args.Output != null && Path.HasExtension(args.Output) && !args.Output.EndsWith("." + c, StringComparison.OrdinalIgnoreCase))
                    throw new BadArgs(Strings.Get("cli_extension", "." + c));
                flags["container"] = c;
            }
            if (flags.ContainsKey("max-size") && !flags.ContainsKey("unit")) spec.Set("unit", "mb");
            foreach (var kv in flags)
            {
                if (kv.Key == "reencode") spec.Set("remux", false);
                else if (kv.Key == "no-autoscale") spec.Set("autoscale", false);
                else spec.Options[kv.Key] = kv.Value;
            }
            bool quality = flags.ContainsKey("codec") || flags.ContainsKey("qp");
            if (command == "trim" && quality) spec.Set("precise", true);
            if (command == "convert" && (quality || flags.ContainsKey("max-res") || flags.ContainsKey("max-fps"))) spec.Set("remux", false);
            return spec;
        }

        static int Run(string appDir, Settings settings, string command, Arguments args, JobContext ctx)
        {
            var spec = Spec(settings, command, args);
            var ff = Tools(appDir);
            var job = spec.Build(path => JobSpec.Probe(ff, path));
            job.FFmpeg = ff.FFmpeg;
            job.Enc = new Encoders { SoftwareForTests = args.Software };
            if (!args.Software) job.Enc.Detect(ff.FFmpeg, args.Encoder ?? settings.Encoder);
            string output = args.Output;
            if (output == null) output = Naming.Unique(spec.Inputs[0], job.Suffix, job.SuggestedExtension, null);
            else if (!Path.HasExtension(output)) output += job.SuggestedExtension;
            else if (job.ForcedExtension != null && !output.EndsWith(job.ForcedExtension, StringComparison.OrdinalIgnoreCase))
                throw new BadArgs(Strings.Get("cli_extension", job.ForcedExtension));
            job.Output = Path.GetFullPath(output);

            var compress = job as CompressJob;
            if (compress != null && CompressJob.MakePlan(compress.Source, compress.MaxBytes, compress.Codec, compress.AutoScale).VideoKbps < CompressJob.MinKbps)
                throw new BadArgs(Strings.Get("err_too_small"));

            if (!args.Quiet)
            {
                string last = null;
                ctx.Progress = (pct, label) =>
                {
                    var parts = label.Split('|');
                    string text = parts.Length > 1 ? Strings.Get(parts[0], parts[1]) : Strings.Get(parts[0]);
                    string line = (int)pct + "% " + text;
                    if (line == last) return;
                    last = line;
                    string left = ctx.TimeLeft;
                    Console.Error.WriteLine(left == null ? line : line + " · " + Strings.Get("eta_left", left));
                };
            }
            ctx.ThrowIfCancelled();
            var result = job.Execute(ctx);
            if (!args.Quiet) Console.WriteLine(Strings.Get("st_done", Fmt.Size(result.Bytes), job.Output));
            return Ok;
        }
    }
}
