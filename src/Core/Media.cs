using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ClipKnife.Core
{
    /// <summary>Basic properties of a media file, as reported by ffprobe.</summary>
    public class MediaInfo
    {
        public string Path;
        public double Duration;
        public int Width;
        public int Height;
        public double Fps = 30;
        public long Bytes;
        public bool HasAudio;
        public bool HasVideo { get { return Width > 0 && Height > 0; } }

        public static MediaInfo Probe(string ffprobe, string path)
        {
            var r = Proc.Run(ffprobe, new[] { "-v", "error", "-show_entries",
                "stream=codec_type,width,height,r_frame_rate:stream_disposition=attached_pic:stream_side_data=rotation:format=duration",
                "-of", "compact=nokey=0", path });
            if (r.Code != 0) throw new InvalidOperationException(r.Error.Trim());
            var info = Parse(r.Output);
            info.Path = path;
            info.Bytes = new FileInfo(path).Length;
            return info;
        }

        /// <summary>Parses ffprobe "compact" output.</summary>
        public static MediaInfo Parse(string text)
        {
            var info = new MediaInfo();
            foreach (var line in text.Split('\n'))
            {
                var map = new Dictionary<string, string>();
                var parts = line.Trim().Split('|');
                foreach (var p in parts)
                {
                    int i = p.IndexOf('=');
                    if (i > 0) map[p.Substring(0, i)] = p.Substring(i + 1);
                }
                if (parts[0] == "format") info.Duration = Num(Get(map, "duration"), 0);
                if (parts[0] != "stream") continue;
                if (Get(map, "codec_type") == "audio") info.HasAudio = true;
                if (Get(map, "codec_type") != "video" || info.Width > 0 || Get(map, "disposition:attached_pic") == "1") continue;
                info.Width = (int)Num(Get(map, "width"), 0);
                info.Height = (int)Num(Get(map, "height"), 0);
                var fr = Get(map, "r_frame_rate").Split('/');
                if (fr.Length == 2 && Num(fr[0], 0) > 0 && Num(fr[1], 0) > 0) info.Fps = Num(fr[0], 30) / Num(fr[1], 1);
                // Phone videos are often stored sideways with a rotation flag; ffmpeg auto-rotates them.
                foreach (var kv in map)
                {
                    if (kv.Key.EndsWith("rotation") && Math.Abs((int)Num(kv.Value, 0)) % 180 == 90)
                    {
                        int w = info.Width; info.Width = info.Height; info.Height = w;
                    }
                }
            }
            return info;
        }

        static string Get(Dictionary<string, string> m, string k) { string v; return m.TryGetValue(k, out v) ? v : ""; }

        public static double Num(string s, double fallback)
        {
            double v;
            return double.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }
    }

    /// <summary>Time and size formatting helpers.</summary>
    public static class Fmt
    {
        public static string N(double v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }

        public static string Time(double s)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, s));
            return string.Format("{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);
        }

        public static string Size(double b)
        {
            if (b >= 1073741824) return (b / 1073741824).ToString("0.00") + " GB";
            if (b >= 1048576) return (b / 1048576).ToString("0.0") + " MB";
            return (b / 1024).ToString("0") + " KB";
        }

        /// <summary>Accepts "90", "1:30", "0:01:30.5". Returns -1 when invalid.</summary>
        public static double ParseTime(string text)
        {
            var parts = (text ?? "").Trim().Split(':');
            if (parts.Length > 3) return -1;
            double total = 0;
            foreach (var p in parts)
            {
                double v = MediaInfo.Num(p, -1);
                if (v < 0) return -1;
                total = total * 60 + v;
            }
            return total;
        }
    }
}
