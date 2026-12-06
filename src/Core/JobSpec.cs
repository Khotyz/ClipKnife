using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ClipKnife.Core
{
    public class JobSpec
    {
        public string Tool { get; set; }
        public List<string> Inputs { get; set; }
        public string Output { get; set; }
        public Dictionary<string, string> Options { get; set; }

        public JobSpec()
        {
            Inputs = new List<string>();
            Options = new Dictionary<string, string>();
        }

        public static Job Empty(string tool)
        {
            switch (tool)
            {
                case "Compress": return new CompressJob();
                case "Vertical": return new VerticalJob();
                case "Trim": return new TrimJob();
                case "Crop": return new CropJob();
                case "Gif": return new GifJob();
                case "Audio": return new AudioJob();
                case "Convert": return new ConvertJob();
                case "Adjust": return new AdjustJob();
                case "Merge": return new MergeJob();
                default: throw new UserError("err_option", "tool");
            }
        }

        public Job Build(Func<string, MediaInfo> probe)
        {
            var job = Empty(Tool);
            job.Read(this, probe);
            job.Output = Output;
            return job;
        }

        public void Set(string key, string value) { Options[key] = value; }
        public void Set(string key, bool value) { Options[key] = value ? "1" : "0"; }
        public void Set(string key, int value) { Options[key] = value.ToString(CultureInfo.InvariantCulture); }
        public void Set(string key, double value) { Options[key] = value.ToString("R", CultureInfo.InvariantCulture); }
        public void Set(string key, Enum value) { Options[key] = value.ToString().ToLowerInvariant(); }

        public bool Has(string key) { return Options.ContainsKey(key); }

        public string Text(string key, string fallback)
        {
            string v;
            return Options.TryGetValue(key, out v) && !string.IsNullOrEmpty(v) ? v : fallback;
        }

        public bool Flag(string key, bool fallback) { return Text(key, fallback ? "1" : "0") == "1"; }

        double Parsed(string key, double fallback)
        {
            string v = Text(key, null);
            if (v == null) return fallback;
            double d = MediaInfo.Num(v, double.NaN);
            if (double.IsNaN(d) || double.IsInfinity(d)) throw new UserError("err_option", key);
            return d;
        }

        public double Number(string key, double fallback, double min, double max)
        {
            double d = Parsed(key, fallback);
            if (d < min || d > max) throw new UserError("err_option", key);
            return d;
        }

        public double Clamped(string key, double fallback, double min, double max)
        {
            return Math.Max(min, Math.Min(max, Parsed(key, fallback)));
        }

        public int Whole(string key, int fallback, int min, int max)
        {
            double d = Number(key, fallback, min, max);
            if (d != Math.Floor(d)) throw new UserError("err_option", key);
            return (int)d;
        }

        public double Seconds(string key, double fallback)
        {
            string v = Text(key, null);
            if (v == null) return fallback;
            double d = v.IndexOf(':') >= 0 ? Fmt.ParseTime(v) : MediaInfo.Num(v, -1);
            if (d < 0 || double.IsNaN(d) || double.IsInfinity(d)) throw new UserError("err_option", key);
            return d;
        }

        public T Pick<T>(string key, T fallback) where T : struct
        {
            string v = Text(key, null);
            if (v == null) return fallback;
            foreach (var name in Enum.GetNames(typeof(T)))
                if (string.Equals(name, v, StringComparison.OrdinalIgnoreCase)) return (T)Enum.Parse(typeof(T), name);
            throw new UserError("err_option", key);
        }

        public static MediaInfo Probe(FFmpegSetup ff, string path)
        {
            if (!File.Exists(path)) throw new UserError("err_not_found", path);
            MediaInfo info;
            try { info = MediaInfo.Probe(ff.FFprobe, Path.GetFullPath(path)); }
            catch (Exception ex) { throw new UserError("err_not_media", ex.Message); }
            if (info.Duration <= 0 || (!info.HasVideo && !info.HasAudio)) throw new UserError("err_not_media", path);
            return info;
        }
    }

    public static class Naming
    {
        public static string Unique(string source, string suffix, string extension, Func<string, bool> reserved)
        {
            string full = Path.GetFullPath(source);
            string dir = Path.GetDirectoryName(full), name = Path.GetFileNameWithoutExtension(full) + suffix;
            string result = Path.Combine(dir, name + extension);
            for (int i = 2; File.Exists(result) || string.Equals(result, full, StringComparison.OrdinalIgnoreCase) || (reserved != null && reserved(result)); i++)
                result = Path.Combine(dir, name + "_" + i + extension);
            return result;
        }
    }
}
