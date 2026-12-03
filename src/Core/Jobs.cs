using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ClipKnife.Core
{
    /// <summary>An error whose message is a translation key.</summary>
    public class UserError : Exception
    {
        public string Detail;
        public UserError(string key, string detail = "") : base(key) { Detail = detail; }
    }

    public class JobResult { public long Bytes; public int ScaledHeight; }

    public abstract class Job
    {
        public string FFmpeg;
        public Encoders Enc = new Encoders();
        public string Output;

        /// <summary>
        /// Renders into a temporary folder and only then moves the file over the destination,
        /// so a failed or cancelled job never damages an existing file.
        /// </summary>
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
                try { Directory.Delete(work, true); } catch (Exception) { }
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
            if (r.Code != 0 || !File.Exists(file) || new FileInfo(file).Length == 0) throw new UserError("err_ffmpeg", r.Error.Trim());
        }

        protected static readonly string[] Aac = { "-c:a", "aac", "-b:a", "192k" };
        protected static readonly string[] FastStart = { "-movflags", "+faststart" };
    }

    public class Plan { public double VideoKbps; public int AudioKbps; public int ScaleHeight; }

    /// <summary>Fits a video under a maximum file size.</summary>
    public class CompressJob : Job
    {
        public MediaInfo Source;
        public Codec Codec = Codec.Hevc;
        public double MaxBytes;
        public bool AutoScale = true;
        public const double MinKbps = 40;

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        /// <summary>Returns the target height (0 keeps the original) so the bitrate is not too low for the resolution.</summary>
        public static int ScaleFor(double kbps, MediaInfo m, Codec c)
        {
            double minBpp = c == Codec.H264 ? 0.045 : c == Codec.Hevc ? 0.03 : 0.025;
            // "p" values refer to the short side, so vertical videos are treated fairly.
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

        public static Plan MakePlan(MediaInfo m, double maxBytes, Codec c, bool autoScale)
        {
            double budget = maxBytes * 8 * 0.95;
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
            // Hardware encoders miss the target bitrate, so measure the result and correct it.
            for (int pass = 1; pass <= 4 && kbps >= MinKbps; pass++)
            {
                int s = AutoScale ? ScaleFor(kbps, Source, Codec) : 0;
                string vf = "format=yuv420p";
                if (s > 0) vf = (Source.Width >= Source.Height ? "scale=-2:" + s : "scale=" + s + ":-2") + ":flags=lanczos," + vf;
                string file = Temp(work, "pass" + pass);
                var a = new List<string> { "-i", Source.Path, "-map", "0:V:0", "-map", "0:a:0?", "-vf", vf };
                a.AddRange(Enc.Bitrate(Codec, (int)Math.Round(kbps)));
                if (Source.HasAudio) a.AddRange(new[] { "-c:a", "aac", "-b:a", plan.AudioKbps + "k" });
                a.AddRange(FastStart);
                a.Add(file);
                Check(Proc.Encode(FFmpeg, a, Source.Duration, "st_pass|" + pass, ctx), file);

                long size = new FileInfo(file).Length;
                if (size <= MaxBytes && size > bestSize) { best = file; bestSize = size; result.ScaledHeight = s; }
                double ratio = size / MaxBytes;
                if (ratio > 1.0) kbps = kbps / ratio * 0.97;
                else if (ratio < 0.88 && !triedUp && pass < 4) { triedUp = true; kbps = kbps * 0.975 / ratio; }
                else break;
            }
            if (best == null) throw new UserError("err_too_small");
            return best;
        }
    }

    /// <summary>Converts a video to 1080x1920 for Shorts, Reels and TikTok.</summary>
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
            a.AddRange(FastStart);
            return Single(work, ctx, a, Preview10s ? Math.Min(10, Source.Duration) : Source.Duration);
        }

        /// <summary>Renders one frame of the layout to a PNG file.</summary>
        public void Snapshot(double at, string png)
        {
            var r = Proc.Run(FFmpeg, new[] { "-hide_banner", "-loglevel", "error", "-y", "-ss", Fmt.N(at), "-i", Source.Path,
                "-filter_complex", Filter().Replace("format=yuv420p[v]", "scale=540:960[v]"), "-map", "[v]", "-frames:v", "1", "-update", "1", png });
            Check(r, png);
        }
    }

    /// <summary>Cuts a section out of a video.</summary>
    public class TrimJob : Job
    {
        public MediaInfo Source;
        public double Start, End;
        public bool Precise;
        public Codec Codec = Codec.H264;
        public int Qp = 20;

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

    /// <summary>Creates an optimized GIF using a per-clip palette.</summary>
    public class GifJob : Job
    {
        public MediaInfo Source;
        public double Start, Length = 5;
        public int Width = 480, Fps = 15;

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

    public enum AudioFormat { Mp3, M4a, Wav }

    /// <summary>Saves the audio track of a file.</summary>
    public class AudioJob : Job
    {
        public MediaInfo Source;
        public AudioFormat Format = AudioFormat.Mp3;
        public bool Normalize;

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            if (!Source.HasAudio) throw new UserError("err_no_audio");
            var a = new List<string> { "-i", Source.Path, "-map", "0:a:0", "-vn" };
            if (Normalize) a.AddRange(new[] { "-af", "loudnorm=I=-14:TP=-1.5:LRA=11", "-ar", "48000" });
            if (Format == AudioFormat.Mp3) a.AddRange(new[] { "-c:a", "libmp3lame", "-q:a", "2" });
            else if (Format == AudioFormat.M4a) a.AddRange(Aac);
            else a.AddRange(new[] { "-c:a", "pcm_s16le" });
            return Single(work, ctx, a, Source.Duration);
        }
    }

    /// <summary>Changes the container or re-encodes with a resolution and frame rate cap.</summary>
    public class ConvertJob : Job
    {
        public MediaInfo Source;
        public bool Remux = true;
        public Codec Codec = Codec.H264;
        public int Qp = 22;
        public int MaxShortSide, MaxFps;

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
            a.AddRange(FastStart);
            return Single(work, ctx, a, Source.Duration);
        }
    }

    public enum Turn { None, Right, Left, Half }

    /// <summary>Speed, rotation, mirroring, muting and loudness normalization.</summary>
    public class AdjustJob : Job
    {
        public MediaInfo Source;
        public double Speed = 1;
        public Turn Rotate = Turn.None;
        public bool Mirror, Mute, Normalize;
        public Codec Codec = Codec.H264;
        public int Qp = 20;

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            if (Speed < 0.25 || Speed > 4) throw new UserError("err_speed");
            bool changeSpeed = Math.Abs(Speed - 1) > 0.001;
            var vf = new List<string>();
            if (Rotate == Turn.Right) vf.Add("transpose=1");
            if (Rotate == Turn.Left) vf.Add("transpose=2");
            if (Rotate == Turn.Half) vf.Add("hflip,vflip");
            if (Mirror) vf.Add("hflip");
            if (changeSpeed) vf.Add("setpts=PTS/" + Fmt.N(Speed));
            bool encodeVideo = vf.Count > 0;

            var af = new List<string>();
            if (changeSpeed)
            {
                double s = Speed;
                while (s < 0.5) { af.Add("atempo=0.5"); s /= 0.5; }
                af.Add("atempo=" + Fmt.N(s));
            }
            if (Normalize) af.Add("loudnorm=I=-14:TP=-1.5:LRA=11");

            var a = new List<string> { "-i", Source.Path, "-map", "0:V:0" };
            if (!Mute) a.AddRange(new[] { "-map", "0:a:0?" });
            if (encodeVideo)
            {
                vf.Add("format=yuv420p");
                a.AddRange(new[] { "-vf", string.Join(",", vf.ToArray()) });
                a.AddRange(Enc.Quality(Codec, Qp));
            }
            else a.AddRange(new[] { "-c:v", "copy" });
            if (!Mute && Source.HasAudio)
            {
                if (af.Count > 0) { a.AddRange(new[] { "-af", string.Join(",", af.ToArray()), "-ar", "48000" }); a.AddRange(Aac); }
                else a.AddRange(Aac);
            }
            a.AddRange(FastStart);
            return Single(work, ctx, a, Source.Duration / Speed);
        }
    }

    /// <summary>Joins several videos, fitting all of them into the frame of the first one.</summary>
    public class MergeJob : Job
    {
        public List<MediaInfo> Sources = new List<MediaInfo>();
        public Codec Codec = Codec.H264;
        public int Qp = 20;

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
                // Every segment needs audio of exactly its own length; silence fills the gaps.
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
            a.AddRange(FastStart);
            return Single(work, ctx, a, total);
        }
    }
}
