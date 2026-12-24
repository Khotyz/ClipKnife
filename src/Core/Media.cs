using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ClipKnife.Core
{
    public class StreamInfo
    {
        public int Index;
        public string Type = "";
        public string Codec = "";
        public string Profile = "";
        public int Width, Height;
        public double Fps;
        public long BitRate;
        public int SampleRate, Channels;
        public string Language = "";
        public bool CoverArt;
    }

    public class MediaInfo
    {
        public string Path;
        public double Duration;
        public int Width;
        public int Height;
        public double Fps = 30;
        public long Bytes;
        public bool HasAudio;
        public string Container = "";
        public long BitRate;
        public List<StreamInfo> Streams = new List<StreamInfo>();
        public bool HasVideo { get { return Width > 0 && Height > 0; } }

        public static MediaInfo Probe(string ffprobe, string path)
        {
            var r = Proc.Run(ffprobe, new[] { "-v", "error", "-show_entries",
                "stream=index,codec_type,codec_name,profile,width,height,r_frame_rate,avg_frame_rate,bit_rate,sample_rate,channels:stream_tags=language:stream_disposition=attached_pic:stream_side_data=rotation:format=duration,format_name,bit_rate",
                "-of", "compact=nokey=0", path });
            if (r.Code != 0) throw new InvalidOperationException(r.Error.Trim());
            var info = Parse(r.Output);
            info.Path = path;
            info.Bytes = new FileInfo(path).Length;
            return info;
        }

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
                if (parts[0] == "format")
                {
                    info.Duration = Num(Get(map, "duration"), 0);
                    info.Container = Get(map, "format_name");
                    info.BitRate = (long)Num(Get(map, "bit_rate"), 0);
                }
                if (parts[0] != "stream") continue;
                info.Streams.Add(ReadStream(map));
                if (Get(map, "codec_type") == "audio") info.HasAudio = true;
                if (Get(map, "codec_type") != "video" || info.Width > 0 || Get(map, "disposition:attached_pic") == "1") continue;
                info.Width = (int)Num(Get(map, "width"), 0);
                info.Height = (int)Num(Get(map, "height"), 0);
                double rate = Ratio(Get(map, "r_frame_rate"));
                if (rate > 0) info.Fps = rate;
                if (Sideways(map)) { int w = info.Width; info.Width = info.Height; info.Height = w; }
            }
            return info;
        }

        static bool Sideways(Dictionary<string, string> map)
        {
            foreach (var kv in map)
                if (kv.Key.EndsWith("rotation") && Math.Abs((int)Num(kv.Value, 0)) % 180 == 90) return true;
            return false;
        }

        static double Ratio(string text)
        {
            var fr = text.Split('/');
            return fr.Length == 2 && Num(fr[0], 0) > 0 && Num(fr[1], 0) > 0 ? Num(fr[0], 0) / Num(fr[1], 1) : 0;
        }

        static StreamInfo ReadStream(Dictionary<string, string> map)
        {
            var s = new StreamInfo
            {
                Index = (int)Num(Get(map, "index"), 0),
                Type = Get(map, "codec_type"),
                Codec = Known(Get(map, "codec_name")),
                Profile = Known(Get(map, "profile")),
                Width = (int)Num(Get(map, "width"), 0),
                Height = (int)Num(Get(map, "height"), 0),
                BitRate = (long)Num(Get(map, "bit_rate"), 0),
                SampleRate = (int)Num(Get(map, "sample_rate"), 0),
                Channels = (int)Num(Get(map, "channels"), 0),
                Language = Known(Get(map, "tag:language")),
                CoverArt = Get(map, "disposition:attached_pic") == "1"
            };
            if (s.Type == "video")
            {
                double avg = Ratio(Get(map, "avg_frame_rate"));
                s.Fps = avg > 0 ? avg : Ratio(Get(map, "r_frame_rate"));
                if (s.CoverArt) s.Fps = 0;
                if (Sideways(map)) { int w = s.Width; s.Width = s.Height; s.Height = w; }
            }
            return s;
        }

        static string Known(string v) { return v == "unknown" || v == "N/A" || v == "und" ? "" : v; }

        public Dictionary<string, object> ToDictionary()
        {
            var streams = new List<object>();
            foreach (var s in Streams)
                streams.Add(new Dictionary<string, object>
                {
                    { "index", s.Index }, { "type", s.Type }, { "codec", s.Codec }, { "profile", s.Profile },
                    { "width", s.Width }, { "height", s.Height }, { "fps", Math.Round(s.Fps, 3) }, { "bitrate", s.BitRate },
                    { "sampleRate", s.SampleRate }, { "channels", s.Channels }, { "language", s.Language }
                });
            return new Dictionary<string, object>
            {
                { "path", Path }, { "container", Container }, { "duration", Duration }, { "bitrate", BitRate }, { "size", Bytes },
                { "width", Width }, { "height", Height }, { "fps", HasVideo ? Math.Round(Fps, 3) : 0 },
                { "hasVideo", HasVideo }, { "hasAudio", HasAudio }, { "heavy", PreviewProxy.IsHeavy(this) }, { "streams", streams }
            };
        }

        static string Get(Dictionary<string, string> m, string k) { string v; return m.TryGetValue(k, out v) ? v : ""; }

        public static double Num(string s, double fallback)
        {
            double v;
            return double.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }
    }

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
