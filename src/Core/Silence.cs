using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ClipKnife.Core
{
    public static class Silence
    {
        public const double MinSilence = 0.5, Padding = 0.12, MinKeep = 0.08;
        public const int ThresholdDb = -35, MaxSegments = 120;
        public const string Denoise = "afftdn=nr=12:nf=-35:tn=1";

        public static string DetectFilter { get { return "silencedetect=noise=" + ThresholdDb + "dB:d=" + MinSilence.ToString(CultureInfo.InvariantCulture); } }

        static readonly Regex Start = new Regex(@"silence_start:\s*(-?[0-9.]+)");
        static readonly Regex End = new Regex(@"silence_end:\s*(-?[0-9.]+)");

        public static List<double[]> Parse(string log, double duration)
        {
            var found = new List<double[]>();
            double open = -1;
            foreach (var line in (log ?? "").Split('\n'))
            {
                var s = Start.Match(line);
                if (s.Success) open = Math.Max(0, Number(s.Groups[1].Value));
                var e = End.Match(line);
                if (e.Success && open >= 0)
                {
                    found.Add(new[] { open, Math.Min(duration, Number(e.Groups[1].Value)) });
                    open = -1;
                }
            }
            if (open >= 0 && open < duration) found.Add(new[] { open, duration });
            return found;
        }

        static double Number(string text)
        {
            double v;
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        public static List<double[]> Keep(List<double[]> silences, double duration)
        {
            var cuts = new List<double[]>();
            foreach (var s in silences)
            {
                double from = s[0] + Padding, to = s[1] - Padding;
                if (s[1] >= duration - 0.001) to = duration;
                if (s[0] <= 0.001) from = 0;
                if (to - from > 0.001) cuts.Add(new[] { from, to });
            }
            cuts.Sort((a, b) => a[0].CompareTo(b[0]));
            while (cuts.Count + 1 > MaxSegments)
            {
                int shortest = 0;
                for (int i = 1; i < cuts.Count; i++)
                    if (cuts[i][1] - cuts[i][0] < cuts[shortest][1] - cuts[shortest][0]) shortest = i;
                cuts.RemoveAt(shortest);
            }
            var keep = new List<double[]>();
            double at = 0;
            foreach (var c in cuts)
            {
                if (c[0] - at >= MinKeep) keep.Add(new[] { at, c[0] });
                at = Math.Max(at, c[1]);
            }
            if (duration - at >= MinKeep) keep.Add(new[] { at, duration });
            return keep;
        }

        public static List<int[]> Cuts(List<double[]> keep, double from, double to, double fps)
        {
            var cuts = new List<int[]>();
            int floor = (int)Math.Floor(to * fps + 1e-6), used = (int)Math.Round(from * fps);
            foreach (var k in keep)
            {
                int a = Math.Max(used, (int)Math.Round(Math.Max(k[0], from) * fps));
                int b = Math.Min(floor, (int)Math.Round(Math.Min(k[1], to) * fps));
                if (b - a < 1) continue;
                cuts.Add(new[] { a, b - a });
                used = b;
            }
            return cuts;
        }

        public static string Loudnorm { get { return "loudnorm=I=-14:TP=-1.5:LRA=11"; } }

        public static double Total(List<double[]> keep)
        {
            double sum = 0;
            foreach (var k in keep) sum += k[1] - k[0];
            return sum;
        }

        public static string Graph(List<double[]> keep, IList<string> video, IList<string> audio, bool withAudio)
        {
            var sb = new StringBuilder();
            var joined = new StringBuilder();
            for (int i = 0; i < keep.Count; i++)
            {
                string range = "start=" + Fmt.N(keep[i][0]) + ":end=" + Fmt.N(keep[i][1]);
                sb.Append("[0:V:0]trim=").Append(range).Append(",setpts=PTS-STARTPTS[v").Append(i).Append("];");
                joined.Append("[v").Append(i).Append("]");
                if (withAudio)
                {
                    sb.Append("[0:a:0]atrim=").Append(range).Append(",asetpts=PTS-STARTPTS[a").Append(i).Append("];");
                    joined.Append("[a").Append(i).Append("]");
                }
            }
            sb.Append(joined).Append("concat=n=").Append(keep.Count).Append(":v=1:a=").Append(withAudio ? 1 : 0).Append(withAudio ? "[cv][ca];" : "[cv];");
            sb.Append("[cv]").Append(string.Join(",", new List<string>(video).ToArray())).Append("[v]");
            if (withAudio)
            {
                var chain = audio.Count > 0 ? string.Join(",", new List<string>(audio).ToArray()) : "anull";
                sb.Append(";[ca]").Append(chain).Append("[a]");
            }
            return sb.ToString();
        }
    }

    public static class Frames
    {
        public static void Save(string ffmpeg, string source, double at, double duration, string output)
        {
            double t = Math.Max(0, Math.Min(at, duration - 0.1));
            var a = new List<string> { "-hide_banner", "-nostdin", "-loglevel", "error", "-y", "-ss", Fmt.N(t), "-i", source, "-map", "0:V:0", "-frames:v", "1" };
            if (!output.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) a.AddRange(new[] { "-q:v", "2" });
            a.Add(output);
            var r = Proc.Run(ffmpeg, a, 120000);
            if (r.Code != 0 || !System.IO.File.Exists(output)) throw new UserError("err_ffmpeg", r.Error.Trim());
        }
    }

    public static class Folders
    {
        static readonly string[] Extensions =
        {
            ".mp4", ".mkv", ".mov", ".avi", ".webm", ".m4v", ".wmv", ".flv", ".ts", ".mts", ".m2ts", ".mpg", ".mpeg", ".3gp",
            ".mp3", ".m4a", ".wav", ".flac", ".ogg", ".opus", ".aac"
        };

        public static List<string> Media(string folder)
        {
            var found = new List<string>();
            foreach (var f in System.IO.Directory.GetFiles(folder))
                if (Array.IndexOf(Extensions, System.IO.Path.GetExtension(f).ToLowerInvariant()) >= 0) found.Add(f);
            found.Sort(StringComparer.OrdinalIgnoreCase);
            return found;
        }
    }
}
