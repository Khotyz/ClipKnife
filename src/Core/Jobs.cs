using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ClipKnife.Core
{
    public class UserError : Exception
    {
        public string Detail, Command;
        public UserError(string key, string detail = "") : base(key) { Detail = detail; }
    }

    public class JobResult { public long Bytes; public int ScaledHeight; }

    public enum Container { Mp4, Mkv }

    public abstract class Job
    {
        public string FFmpeg;
        public Encoders Enc = new Encoders();
        public string Output;

        public abstract string Tool { get; }
        public virtual string ForcedExtension { get { return null; } }
        public virtual string Suffix { get { return "_" + Tool.ToLowerInvariant(); } }
        public virtual string SuggestedExtension { get { return ForcedExtension ?? ".mp4"; } }
        public virtual Codec? EncodingCodec { get { return null; } }

        public JobSpec ToSpec()
        {
            var spec = new JobSpec { Tool = Tool, Output = Output };
            foreach (var input in Inputs()) spec.Inputs.Add(input);
            Write(spec);
            return spec;
        }

        protected abstract void Write(JobSpec spec);
        public abstract void Read(JobSpec spec, Func<string, MediaInfo> probe);

        public JobResult Execute(JobContext ctx)
        {
            foreach (var input in Inputs())
                if (string.Equals(Path.GetFullPath(input), Path.GetFullPath(Output), StringComparison.OrdinalIgnoreCase))
                    throw new UserError("err_same_file");
            string dir = Path.GetDirectoryName(Path.GetFullPath(Output));
            Directory.CreateDirectory(dir);
            string work = Path.Combine(dir, ".clipknife_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            var di = Directory.CreateDirectory(work);
            try
            {
                di.Attributes |= FileAttributes.Hidden;
                var result = new JobResult();
                string made = Render(work, ctx, result);
                ctx.ThrowIfCancelled();
                result.Bytes = new FileInfo(made).Length;
                if (File.Exists(Output)) File.Delete(Output);
                File.Move(made, Output);
                return result;
            }
            finally
            {
                try { Directory.Delete(work, true); } catch (Exception logged) { Log.Error("Jobs#1", logged); }
            }
        }

        protected abstract IEnumerable<string> Inputs();
        protected abstract string Render(string work, JobContext ctx, JobResult result);

        protected string Temp(string work, string name) { return Path.Combine(work, name + Path.GetExtension(Output)); }

        protected string Single(string work, JobContext ctx, List<string> args, double duration)
        {
            string tmp = Temp(work, "out");
            args.Add(tmp);
            Check(Proc.Encode(FFmpeg, args, duration, "st_processing", ctx), tmp);
            return tmp;
        }

        protected static void Check(ProcResult r, string file)
        {
            if (r.Code == 0 && File.Exists(file) && new FileInfo(file).Length > 0) return;
            Log.Warn("FFmpeg exited with " + r.Code + ": " + r.Command + Environment.NewLine + r.Error);
            throw new UserError("err_ffmpeg", r.Error.Trim()) { Command = r.Command };
        }

        protected static readonly string[] Aac = { "-c:a", "aac", "-b:a", "192k" };
        protected void AddFastStart(List<string> args)
        {
            if (!string.Equals(Path.GetExtension(Output), ".mkv", StringComparison.OrdinalIgnoreCase))
                args.AddRange(new[] { "-movflags", "+faststart" });
        }

        protected static MediaInfo Source1(JobSpec spec, Func<string, MediaInfo> probe, bool needsVideo)
        {
            if (spec.Inputs.Count != 1) throw new UserError("err_one_input");
            var m = probe(spec.Inputs[0]);
            if (needsVideo && !m.HasVideo) throw new UserError("err_need_video");
            return m;
        }
    }

    public class Plan { public double VideoKbps; public int AudioKbps; public int ScaleHeight; }

    public class CompressJob : Job
    {
        public MediaInfo Source;
        public Codec Codec = Codec.Hevc;
        public double MaxBytes;
        public bool AutoScale = true;
        public const double MinKbps = 40;
        public Container Container = Container.Mp4;

        public override string Tool { get { return "Compress"; } }
        public override string Suffix { get { return "_compressed"; } }
        public override string ForcedExtension { get { return Container == Container.Mkv ? ".mkv" : ".mp4"; } }
        public override Codec? EncodingCodec { get { return Codec; } }

        protected override void Write(JobSpec s)
        {
            s.Set("codec", Codec);
            s.Set("max-size", MaxBytes / 1048576.0);
            s.Set("unit", "mb");
            s.Set("autoscale", AutoScale);
            s.Set("container", Container);
        }

        public override void Read(JobSpec s, Func<string, MediaInfo> probe)
        {
            Source = Source1(s, probe, true);
            Codec = s.Pick("codec", Codec.Hevc);
            double size = s.Number("max-size", 0, 0, 1e9);
            string unit = s.Text("unit", "mb").ToLowerInvariant();
            if (unit != "mb" && unit != "gb") throw new UserError("err_option", "unit");
            if (size <= 0) throw new UserError("est_bad");
            MaxBytes = size * (unit == "gb" ? 1073741824.0 : 1048576.0);
            AutoScale = s.Flag("autoscale", true);
            Container = s.Pick("container", Container.Mp4);
        }

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        public static int ScaleFor(double kbps, MediaInfo m, Codec c)
        {
            double minBpp = c == Codec.H264 ? 0.045 : c == Codec.Hevc ? 0.03 : 0.025;
            int shortSide = Math.Min(m.Width, m.Height);
            var candidates = new List<int> { shortSide };
            foreach (int s in new[] { 2160, 1440, 1080, 720, 540, 480, 360 }) if (s < shortSide) candidates.Add(s);
            foreach (int s in candidates)
            {
                double ratio = (double)s / shortSide;
                if (kbps * 1000 / (m.Width * ratio * m.Height * ratio * m.Fps) >= minBpp) return s == shortSide ? 0 : s;
            }
            return shortSide > 360 ? 360 : 0;
        }

        public const double TargetFill = 0.97, RetryBelow = 0.93, Safety = 0.985;
        const int MaxPasses = 4;

        public static double NextBitrate(double kbps, double size, double maxBytes, bool triedUp, int pass)
        {
            double ratio = size / maxBytes;
            if (ratio > 1.0) return kbps / ratio * Safety;
            if (ratio < RetryBelow && !triedUp && pass < MaxPasses) return kbps * Safety / ratio;
            return 0;
        }

        public static Plan MakePlan(MediaInfo m, double maxBytes, Codec c, bool autoScale)
        {
            double budget = maxBytes * 8 * TargetFill;
            var p = new Plan { AudioKbps = m.HasAudio ? 128 : 0 };
            p.VideoKbps = (budget / m.Duration - p.AudioKbps * 1000) / 1000;
            if (m.HasAudio && p.VideoKbps < 300)
            {
                p.AudioKbps = 64;
                p.VideoKbps = (budget / m.Duration - p.AudioKbps * 1000) / 1000;
            }
            if (autoScale && p.VideoKbps > 0) p.ScaleHeight = ScaleFor(p.VideoKbps, m, c);
            return p;
        }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            var plan = MakePlan(Source, MaxBytes, Codec, AutoScale);
            double kbps = plan.VideoKbps;
            string best = null;
            long bestSize = 0;
            bool triedUp = false;
            for (int pass = 1; pass <= MaxPasses && kbps >= MinKbps; pass++)
            {
                int s = AutoScale ? ScaleFor(kbps, Source, Codec) : 0;
                string vf = "format=yuv420p";
                if (s > 0) vf = (Source.Width >= Source.Height ? "scale=-2:" + s : "scale=" + s + ":-2") + ":flags=lanczos," + vf;
                string file = Temp(work, "pass" + pass);
                var a = new List<string> { "-i", Source.Path, "-map", "0:V:0", "-map", "0:a:0?", "-vf", vf };
                a.AddRange(Enc.Bitrate(Codec, (int)Math.Round(kbps)));
                if (Source.HasAudio) a.AddRange(new[] { "-c:a", "aac", "-b:a", plan.AudioKbps + "k" });
                AddFastStart(a);
                a.Add(file);
                Check(Proc.Encode(FFmpeg, a, Source.Duration, "st_pass|" + pass, ctx), file);

                long size = new FileInfo(file).Length;
                if (size <= MaxBytes && size > bestSize) { best = file; bestSize = size; result.ScaledHeight = s; }
                double next = NextBitrate(kbps, size, MaxBytes, triedUp, pass);
                if (next <= 0) break;
                if (size <= MaxBytes) triedUp = true;
                kbps = next;
            }
            if (best == null) throw new UserError("err_too_small");
            return best;
        }
    }

    public class VerticalJob : Job
    {
        public MediaInfo Source;
        public Codec Codec = Codec.H264;
        public double Zoom = 1.18;
        public int OffsetX, OffsetY;
        public int Blur = 25;
        public bool BlackBackground;
        public int Qp = 20;
        public bool Preview10s;

        public override string Tool { get { return "Vertical"; } }
        public override string Suffix { get { return "_9x16"; } }
        public override string ForcedExtension { get { return ".mp4"; } }
        public override Codec? EncodingCodec { get { return Codec; } }

        protected override void Write(JobSpec s)
        {
            s.Set("codec", Codec);
            s.Set("qp", Qp);
            s.Set("zoom", Zoom);
            s.Set("offset-x", OffsetX);
            s.Set("offset-y", OffsetY);
            s.Set("blur", Blur);
            s.Set("black", BlackBackground);
            s.Set("sample", Preview10s);
        }

        public override void Read(JobSpec s, Func<string, MediaInfo> probe)
        {
            Source = Source1(s, probe, true);
            Codec = s.Pick("codec", Codec.H264);
            Qp = s.Whole("qp", 20, 0, 51);
            Zoom = s.Clamped("zoom", 1.18, 1, 4);
            OffsetX = (int)s.Clamped("offset-x", 0, -4000, 4000);
            OffsetY = (int)s.Clamped("offset-y", 0, -4000, 4000);
            Blur = (int)s.Clamped("blur", 25, 0, 60);
            BlackBackground = s.Flag("black", false);
            Preview10s = s.Flag("sample", false);
        }

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        public string Filter()
        {
            int fg = (int)Math.Round(1080 * Math.Max(1.0, Zoom));
            if (fg % 2 != 0) fg++;
            string bg = BlackBackground
                ? "[0:V:0]scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,drawbox=c=black:t=fill[bg];"
                : "[0:V:0]scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,gblur=sigma=" + Blur + "[bg];";
            return bg + "[0:V:0]scale=" + fg + ":-2:flags=lanczos[fg];" +
                   "[bg][fg]overlay=x=(W-w)/2+(" + OffsetX + "):y=(H-h)/2+(" + OffsetY + "),setsar=1,format=yuv420p[v]";
        }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            var a = new List<string> { "-i", Source.Path };
            if (Preview10s) a.AddRange(new[] { "-t", "10" });
            a.AddRange(new[] { "-filter_complex", Filter(), "-map", "[v]", "-map", "0:a:0?" });
            a.AddRange(Enc.Quality(Codec, Qp));
            a.AddRange(Aac);
            AddFastStart(a);
            return Single(work, ctx, a, Preview10s ? Math.Min(10, Source.Duration) : Source.Duration);
        }

        public void Snapshot(double at, string png)
        {
            var r = Proc.Run(FFmpeg, new[] { "-hide_banner", "-loglevel", "error", "-y", "-ss", Fmt.N(at), "-i", Source.Path,
                "-filter_complex", Filter().Replace("format=yuv420p[v]", "scale=540:960[v]"), "-map", "[v]", "-frames:v", "1", "-update", "1", png });
            Check(r, png);
        }
    }

    public class TrimJob : Job
    {
        public MediaInfo Source;
        public double Start, End;
        public bool Precise;
        public Codec Codec = Codec.H264;
        public int Qp = 20;

        public override string Tool { get { return "Trim"; } }
        public override string SuggestedExtension { get { return Precise || Source == null ? ".mp4" : Path.GetExtension(Source.Path); } }
        public override Codec? EncodingCodec { get { return Precise ? Codec : (Codec?)null; } }

        protected override void Write(JobSpec s)
        {
            s.Set("start", Start);
            s.Set("end", End);
            s.Set("precise", Precise);
            s.Set("codec", Codec);
            s.Set("qp", Qp);
        }

        public override void Read(JobSpec s, Func<string, MediaInfo> probe)
        {
            Source = Source1(s, probe, true);
            Start = s.Seconds("start", 0);
            End = s.Seconds("end", Source.Duration);
            Precise = s.Flag("precise", false);
            Codec = s.Pick("codec", Codec.H264);
            Qp = s.Whole("qp", 20, 0, 51);
        }

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            double len = End - Start;
            if (len <= 0 || Start >= Source.Duration) throw new UserError("err_range");
            var a = new List<string> { "-ss", Fmt.N(Start), "-i", Source.Path, "-t", Fmt.N(len), "-map", "0:V:0", "-map", "0:a?" };
            if (Precise) { a.AddRange(new[] { "-vf", "format=yuv420p" }); a.AddRange(Enc.Quality(Codec, Qp)); a.AddRange(Aac); }
            else a.AddRange(new[] { "-c", "copy", "-avoid_negative_ts", "make_zero" });
            return Single(work, ctx, a, len);
        }
    }

    public class GifJob : Job
    {
        public MediaInfo Source;
        public double Start, Length = 5;
        public int Width = 480, Fps = 15;

        public override string Tool { get { return "Gif"; } }
        public override string Suffix { get { return ""; } }
        public override string ForcedExtension { get { return ".gif"; } }

        protected override void Write(JobSpec s)
        {
            s.Set("start", Start);
            s.Set("length", Length);
            s.Set("width", Width);
            s.Set("fps", Fps);
        }

        public override void Read(JobSpec s, Func<string, MediaInfo> probe)
        {
            Source = Source1(s, probe, true);
            Start = s.Seconds("start", 0);
            Length = s.Has("end") ? s.Seconds("end", 0) - Start : s.Number("length", 5, 0, 1e6);
            Width = s.Whole("width", 480, 16, 4096);
            Fps = s.Whole("fps", 15, 1, 60);
        }

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            if (Length <= 0 || Start >= Source.Duration) throw new UserError("err_range");
            double len = Math.Min(Length, Source.Duration - Start);
            var a = new List<string> { "-ss", Fmt.N(Start), "-t", Fmt.N(len), "-i", Source.Path, "-filter_complex",
                "[0:V:0]fps=" + Fps + ",scale='min(" + Width + ",iw)':-2:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4",
                "-loop", "0" };
            return Single(work, ctx, a, len);
        }
    }

    public enum AudioFormat { Mp3, M4a, Wav, Flac, Opus, Aac }

    public class AudioJob : Job
    {
        public MediaInfo Source;
        public AudioFormat Format = AudioFormat.Mp3;
        public bool Normalize, Denoise;

        public override string Tool { get { return "Audio"; } }
        public override string ForcedExtension { get { return Extension(Format); } }

        public static string Extension(AudioFormat f) { return "." + f.ToString().ToLowerInvariant(); }

        protected override void Write(JobSpec s)
        {
            s.Set("format", Format);
            s.Set("normalize", Normalize);
            s.Set("denoise", Denoise);
        }

        public override void Read(JobSpec s, Func<string, MediaInfo> probe)
        {
            Source = Source1(s, probe, false);
            Format = s.Pick("format", AudioFormat.Mp3);
            Normalize = s.Flag("normalize", false);
            Denoise = s.Flag("denoise", false);
        }

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            if (!Source.HasAudio) throw new UserError("err_no_audio");
            var a = new List<string> { "-i", Source.Path, "-map", "0:a:0", "-vn" };
            var filters = new List<string>();
            if (Denoise) filters.Add(Silence.Denoise);
            if (Normalize) filters.Add("loudnorm=I=-14:TP=-1.5:LRA=11");
            if (filters.Count > 0) a.AddRange(new[] { "-af", string.Join(",", filters.ToArray()), "-ar", "48000" });
            if (Format == AudioFormat.Mp3) a.AddRange(new[] { "-c:a", "libmp3lame", "-q:a", "2" });
            else if (Format == AudioFormat.M4a || Format == AudioFormat.Aac) a.AddRange(Aac);
            else if (Format == AudioFormat.Flac) a.AddRange(new[] { "-c:a", "flac", "-compression_level", "8" });
            else if (Format == AudioFormat.Opus) a.AddRange(new[] { "-c:a", "libopus", "-b:a", "128k" });
            else a.AddRange(new[] { "-c:a", "pcm_s16le" });
            return Single(work, ctx, a, Source.Duration);
        }
    }

    public class ConvertJob : Job
    {
        public MediaInfo Source;
        public bool Remux = true;
        public Codec Codec = Codec.H264;
        public int Qp = 22;
        public int MaxShortSide, MaxFps;
        public string Extension = ".mp4";

        public override string Tool { get { return "Convert"; } }
        public override string Suffix { get { return "_converted"; } }
        public override string SuggestedExtension { get { return Extension; } }
        public override Codec? EncodingCodec { get { return Remux ? (Codec?)null : Codec; } }

        protected override void Write(JobSpec s)
        {
            s.Set("remux", Remux);
            s.Set("codec", Codec);
            s.Set("qp", Qp);
            s.Set("max-res", MaxShortSide);
            s.Set("max-fps", MaxFps);
            string ext = Output == null ? Extension : Path.GetExtension(Output);
            s.Set("container", ext.TrimStart('.').ToLowerInvariant());
        }

        public override void Read(JobSpec s, Func<string, MediaInfo> probe)
        {
            Source = Source1(s, probe, true);
            Remux = s.Flag("remux", true);
            Codec = s.Pick("codec", Codec.H264);
            Qp = s.Whole("qp", 22, 0, 51);
            MaxShortSide = s.Whole("max-res", 0, 0, 8640);
            MaxFps = s.Whole("max-fps", 0, 0, 1000);
            Extension = "." + s.Text("container", "mp4").ToLowerInvariant();
        }

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            var a = new List<string> { "-i", Source.Path, "-map", "0:V:0", "-map", "0:a?" };
            if (Remux) a.AddRange(new[] { "-c", "copy" });
            else
            {
                var vf = new List<string>();
                if (MaxShortSide > 0 && Math.Min(Source.Width, Source.Height) > MaxShortSide)
                {
                    vf.Add((Source.Width >= Source.Height ? "scale=-2:" + MaxShortSide : "scale=" + MaxShortSide + ":-2") + ":flags=lanczos");
                    result.ScaledHeight = MaxShortSide;
                }
                if (MaxFps > 0 && Source.Fps > MaxFps + 0.5) vf.Add("fps=" + MaxFps);
                vf.Add("format=yuv420p");
                a.AddRange(new[] { "-vf", string.Join(",", vf.ToArray()) });
                a.AddRange(Enc.Quality(Codec, Qp));
                a.AddRange(Aac);
            }
            AddFastStart(a);
            return Single(work, ctx, a, Source.Duration);
        }
    }

    public enum Turn { None, Right, Left, Half }

    public class AdjustJob : Job
    {
        public MediaInfo Source;
        public double Speed = 1;
        public Turn Rotate = Turn.None;
        public bool Mirror, Mute, Normalize, Denoise, RemoveSilence;
        public double FadeIn, FadeOut;
        public Codec Codec = Codec.H264;
        public int Qp = 20;

        public override string Tool { get { return "Adjust"; } }
        public override string Suffix { get { return "_adjusted"; } }

        public bool ChangesVideo
        {
            get { return RemoveSilence || Mirror || Rotate != Turn.None || Math.Abs(Speed - 1) > 0.001 || FadeIn > 0 || FadeOut > 0; }
        }

        public override Codec? EncodingCodec { get { return ChangesVideo ? Codec : (Codec?)null; } }

        protected override void Write(JobSpec s)
        {
            s.Set("speed", Speed);
            s.Set("rotate", Rotate);
            s.Set("mirror", Mirror);
            s.Set("mute", Mute);
            s.Set("normalize", Normalize);
            s.Set("denoise", Denoise);
            s.Set("remove-silence", RemoveSilence);
            s.Set("fade-in", FadeIn);
            s.Set("fade-out", FadeOut);
            s.Set("codec", Codec);
            s.Set("qp", Qp);
        }

        public override void Read(JobSpec s, Func<string, MediaInfo> probe)
        {
            Source = Source1(s, probe, true);
            Speed = s.Number("speed", 1, 0.25, 4);
            Rotate = s.Pick("rotate", Turn.None);
            Mirror = s.Flag("mirror", false);
            Mute = s.Flag("mute", false);
            Normalize = s.Flag("normalize", false);
            Denoise = s.Flag("denoise", false);
            RemoveSilence = s.Flag("remove-silence", false);
            FadeIn = s.Number("fade-in", 0, 0, 1e6);
            FadeOut = s.Number("fade-out", 0, 0, 1e6);
            Codec = s.Pick("codec", Codec.H264);
            Qp = s.Whole("qp", 20, 0, 51);
        }

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            if (Speed < 0.25 || Speed > 4) throw new UserError("err_speed");
            bool changeSpeed = Math.Abs(Speed - 1) > 0.001;
            bool withAudio = !Mute && Source.HasAudio;
            List<double[]> keep = null;
            double span = Source.Duration;
            if (RemoveSilence)
            {
                if (!Source.HasAudio) throw new UserError("err_no_audio");
                var probe = new List<string> { "-i", Source.Path, "-map", "0:a:0", "-af", Silence.DetectFilter, "-f", "null", "-" };
                var found = Proc.Encode(FFmpeg, probe, Source.Duration, "st_analyzing", ctx, "info");
                if (found.Code != 0)
                {
                    Log.Warn("FFmpeg exited with " + found.Code + ": " + found.Command + Environment.NewLine + found.Error);
                    throw new UserError("err_ffmpeg", found.Error.Trim()) { Command = found.Command };
                }
                keep = Silence.Keep(Silence.Parse(found.Error, Source.Duration), Source.Duration);
                if (keep.Count == 0) throw new UserError("err_all_silent");
                span = Silence.Total(keep);
            }
            var vf = new List<string>();
            if (Rotate == Turn.Right) vf.Add("transpose=1");
            if (Rotate == Turn.Left) vf.Add("transpose=2");
            if (Rotate == Turn.Half) vf.Add("hflip,vflip");
            if (Mirror) vf.Add("hflip");
            if (changeSpeed) vf.Add("setpts=PTS/" + Fmt.N(Speed));
            double length = span / Speed;
            if (FadeIn < 0 || FadeOut < 0 || FadeIn > length || FadeOut > length) throw new UserError("err_fade");
            string outStart = Fmt.N(Math.Max(0, length - FadeOut));
            if (FadeIn > 0) vf.Add("fade=t=in:st=0:d=" + Fmt.N(FadeIn));
            if (FadeOut > 0) vf.Add("fade=t=out:st=" + outStart + ":d=" + Fmt.N(FadeOut));
            bool encodeVideo = vf.Count > 0 || keep != null;

            var af = new List<string>();
            if (Denoise) af.Add(Silence.Denoise);
            if (changeSpeed)
            {
                double s = Speed;
                while (s < 0.5) { af.Add("atempo=0.5"); s /= 0.5; }
                af.Add("atempo=" + Fmt.N(s));
            }
            if (Normalize) af.Add("loudnorm=I=-14:TP=-1.5:LRA=11");
            if (FadeIn > 0) af.Add("afade=t=in:st=0:d=" + Fmt.N(FadeIn));
            if (FadeOut > 0) af.Add("afade=t=out:st=" + outStart + ":d=" + Fmt.N(FadeOut));

            var a = new List<string> { "-i", Source.Path };
            if (keep != null)
            {
                vf.Add("format=yuv420p");
                a.AddRange(new[] { "-filter_complex", Silence.Graph(keep, vf, af, withAudio), "-map", "[v]" });
                if (withAudio) a.AddRange(new[] { "-map", "[a]", "-ar", "48000" });
                a.AddRange(Enc.Quality(Codec, Qp));
            }
            else
            {
                a.AddRange(new[] { "-map", "0:V:0" });
                if (!Mute) a.AddRange(new[] { "-map", "0:a:0?" });
                if (encodeVideo)
                {
                    vf.Add("format=yuv420p");
                    a.AddRange(new[] { "-vf", string.Join(",", vf.ToArray()) });
                    a.AddRange(Enc.Quality(Codec, Qp));
                }
                else a.AddRange(new[] { "-c:v", "copy" });
                if (withAudio && af.Count > 0) a.AddRange(new[] { "-af", string.Join(",", af.ToArray()), "-ar", "48000" });
            }
            if (withAudio) a.AddRange(Aac);
            AddFastStart(a);
            return Single(work, ctx, a, length);
        }
    }

    public class MergeJob : Job
    {
        public List<MediaInfo> Sources = new List<MediaInfo>();
        public Codec Codec = Codec.H264;
        public int Qp = 20;
        public Container Container = Container.Mp4;

        public override string Tool { get { return "Merge"; } }
        public override string Suffix { get { return "_merged"; } }
        public override string ForcedExtension { get { return Container == Container.Mkv ? ".mkv" : ".mp4"; } }
        public override Codec? EncodingCodec { get { return Codec; } }

        protected override void Write(JobSpec s)
        {
            s.Set("codec", Codec);
            s.Set("qp", Qp);
            s.Set("container", Container);
        }

        public override void Read(JobSpec s, Func<string, MediaInfo> probe)
        {
            if (s.Inputs.Count < 2) throw new UserError("err_merge_count");
            Sources = new List<MediaInfo>();
            foreach (var input in s.Inputs)
            {
                var m = probe(input);
                if (!m.HasVideo) throw new UserError("err_need_video");
                Sources.Add(m);
            }
            Codec = s.Pick("codec", Codec.H264);
            Qp = s.Whole("qp", 20, 0, 51);
            Container = s.Pick("container", Container.Mp4);
        }

        protected override IEnumerable<string> Inputs()
        {
            foreach (var s in Sources) yield return s.Path;
        }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            if (Sources.Count < 2) throw new UserError("err_merge_count");
            int w = Sources[0].Width / 2 * 2, h = Sources[0].Height / 2 * 2;
            string fps = Fmt.N(Math.Min(120, Sources[0].Fps));
            var a = new List<string>();
            var f = new StringBuilder();
            var pads = new StringBuilder();
            double total = 0;
            foreach (var s in Sources) { a.AddRange(new[] { "-i", s.Path }); total += s.Duration; }
            for (int i = 0; i < Sources.Count; i++)
            {
                string d = Fmt.N(Sources[i].Duration);
                f.AppendFormat(CultureInfo.InvariantCulture,
                    "[{0}:V:0]scale={1}:{2}:force_original_aspect_ratio=decrease,pad={1}:{2}:(ow-iw)/2:(oh-ih)/2,setsar=1,fps={3},format=yuv420p,setpts=PTS-STARTPTS[v{0}];", i, w, h, fps);
                if (Sources[i].HasAudio)
                    f.AppendFormat("[{0}:a:0]aresample=48000,aformat=channel_layouts=stereo,apad,atrim=duration={1},asetpts=PTS-STARTPTS[a{0}];", i, d);
                else
                    f.AppendFormat("anullsrc=r=48000:cl=stereo,atrim=duration={1}[a{0}];", i, d);
                pads.AppendFormat("[v{0}][a{0}]", i);
            }
            f.Append(pads).AppendFormat("concat=n={0}:v=1:a=1[v][a]", Sources.Count);
            a.AddRange(new[] { "-filter_complex", f.ToString(), "-map", "[v]", "-map", "[a]" });
            a.AddRange(Enc.Quality(Codec, Qp));
            a.AddRange(Aac);
            AddFastStart(a);
            return Single(work, ctx, a, total);
        }
    }
}
