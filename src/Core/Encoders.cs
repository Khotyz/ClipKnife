using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace ClipKnife.Core
{
    public enum Codec { H264, Hevc, Av1 }

    public enum Vendor { Amd, Nvidia, Software }

    public class Encoders
    {
        public bool SoftwareForTests;

        static readonly Dictionary<Codec, string> Amd = new Dictionary<Codec, string>
            { { Codec.H264, "h264_amf" }, { Codec.Hevc, "hevc_amf" }, { Codec.Av1, "av1_amf" } };
        static readonly Dictionary<Codec, string> Nvidia = new Dictionary<Codec, string>
            { { Codec.H264, "h264_nvenc" }, { Codec.Hevc, "hevc_nvenc" }, { Codec.Av1, "av1_nvenc" } };
        static readonly Dictionary<Codec, string[]> Software = new Dictionary<Codec, string[]>
        {
            { Codec.H264, new[] { "libx264", "libopenh264", "h264_mf" } },
            { Codec.Hevc, new[] { "libx265" } },
            { Codec.Av1, new[] { "libsvtav1", "libaom-av1" } }
        };

        readonly Dictionary<Codec, Dictionary<Vendor, string>> found = new Dictionary<Codec, Dictionary<Vendor, string>>();
        readonly Dictionary<Codec, KeyValuePair<Vendor, string>> chosen = new Dictionary<Codec, KeyValuePair<Vendor, string>>();

        public string Preference = "auto";
        public bool Detected { get; private set; }
        public Dictionary<Codec, Dictionary<Vendor, string>> Matrix { get { return found; } }

        public static string[] Preferences { get { return new[] { "auto", "amd", "nvidia", "software" }; } }

        public static string VendorName(Vendor v)
        {
            return v == Vendor.Amd ? "AMD" : v == Vendor.Nvidia ? "NVIDIA" : "Software";
        }

        public static string CodecName(Codec c)
        {
            return c == Codec.H264 ? "H.264" : c == Codec.Hevc ? "HEVC" : "AV1";
        }

        public static bool ValidPreference(string value)
        {
            return Array.IndexOf(Preferences, (value ?? "").ToLowerInvariant()) >= 0;
        }

        public static HashSet<string> ParseList(string text)
        {
            var names = new HashSet<string>();
            foreach (var line in (text ?? "").Split('\n'))
            {
                var parts = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && parts[0].Length == 6 && parts[0][0] == 'V') names.Add(parts[1]);
            }
            return names;
        }

        public void Detect(string ffmpeg, string preference)
        {
            var listed = ParseList(Proc.Run(ffmpeg, new[] { "-hide_banner", "-encoders" }, 20000).Output);
            var tests = new List<Task<KeyValuePair<KeyValuePair<Codec, Vendor>, string>>>();
            foreach (Codec c in Enum.GetValues(typeof(Codec)))
            {
                var codec = c;
                var candidates = new List<KeyValuePair<Vendor, string>>
                {
                    new KeyValuePair<Vendor, string>(Vendor.Amd, Amd[c]),
                    new KeyValuePair<Vendor, string>(Vendor.Nvidia, Nvidia[c])
                };
                foreach (var name in Software[c]) candidates.Add(new KeyValuePair<Vendor, string>(Vendor.Software, name));
                foreach (var pair in candidates.Where(p => listed.Contains(p.Value) || listed.Count == 0).GroupBy(p => p.Key))
                {
                    var vendor = pair.Key;
                    var names = pair.Select(p => p.Value).ToList();
                    tests.Add(Task.Factory.StartNew(() =>
                    {
                        foreach (var name in names)
                        {
                            try { if (WorksName(ffmpeg, name)) return new KeyValuePair<KeyValuePair<Codec, Vendor>, string>(new KeyValuePair<Codec, Vendor>(codec, vendor), name); }
                            catch (Exception logged) { Log.Error("Encoders#1", logged); }
                        }
                        return new KeyValuePair<KeyValuePair<Codec, Vendor>, string>(new KeyValuePair<Codec, Vendor>(codec, vendor), null);
                    }));
                }
            }
            var matrix = new Dictionary<Codec, Dictionary<Vendor, string>>();
            foreach (var t in tests)
            {
                var r = t.Result;
                if (r.Value == null) continue;
                if (!matrix.ContainsKey(r.Key.Key)) matrix[r.Key.Key] = new Dictionary<Vendor, string>();
                matrix[r.Key.Key][r.Key.Value] = r.Value;
            }
            Fill(matrix);
            Select(preference);
        }

        public void Fill(Dictionary<Codec, Dictionary<Vendor, string>> matrix)
        {
            found.Clear();
            foreach (var kv in matrix) found[kv.Key] = new Dictionary<Vendor, string>(kv.Value);
            Detected = true;
        }

        public static Vendor[] Order(string preference)
        {
            string p = (preference ?? "auto").ToLowerInvariant();
            if (p == "amd") return new[] { Vendor.Amd, Vendor.Nvidia, Vendor.Software };
            if (p == "nvidia") return new[] { Vendor.Nvidia, Vendor.Amd, Vendor.Software };
            if (p == "software") return new[] { Vendor.Software, Vendor.Nvidia, Vendor.Amd };
            return new[] { Vendor.Nvidia, Vendor.Amd, Vendor.Software };
        }

        public void Select(string preference)
        {
            Preference = ValidPreference(preference) ? preference.ToLowerInvariant() : "auto";
            chosen.Clear();
            foreach (var kv in found)
                foreach (var vendor in Order(Preference))
                {
                    string name;
                    if (!kv.Value.TryGetValue(vendor, out name)) continue;
                    chosen[kv.Key] = new KeyValuePair<Vendor, string>(vendor, name);
                    break;
                }
        }

        public bool Usable(Codec c) { return SoftwareForTests || chosen.ContainsKey(c); }

        public Vendor? VendorOf(Codec c)
        {
            if (SoftwareForTests) return Vendor.Software;
            return chosen.ContainsKey(c) ? chosen[c].Key : (Vendor?)null;
        }

        public bool Available(Vendor v)
        {
            return found.Values.Any(d => d.ContainsKey(v));
        }

        public string Summary()
        {
            var parts = new List<string>();
            foreach (Vendor v in Enum.GetValues(typeof(Vendor)))
            {
                var codecs = chosen.Where(kv => kv.Value.Key == v).Select(kv => kv.Key).OrderBy(c => c).Select(CodecName).ToArray();
                if (codecs.Length > 0) parts.Add(VendorName(v) + ": " + string.Join(", ", codecs));
            }
            return string.Join(" · ", parts.ToArray());
        }

        public string Name(Codec c)
        {
            if (SoftwareForTests) return c == Codec.H264 ? "libx264" : c == Codec.Hevc ? "libx265" : "libaom-av1";
            return chosen.ContainsKey(c) ? chosen[c].Value : Amd[c];
        }

        Vendor Kind(Codec c) { return SoftwareForTests ? Vendor.Software : chosen.ContainsKey(c) ? chosen[c].Key : Vendor.Amd; }

        static string N(int v) { return v.ToString(CultureInfo.InvariantCulture); }

        public List<string> Bitrate(Codec c, int kbps)
        {
            string name = Name(c);
            var a = new List<string> { "-c:v", name };
            var rate = new[] { "-b:v", kbps + "k", "-maxrate", (int)(kbps * 1.1) + "k", "-bufsize", (kbps * 2) + "k" };
            switch (Kind(c))
            {
                case Vendor.Amd:
                    a.AddRange(new[] { "-quality", "quality", "-rc", "vbr_peak" });
                    break;
                case Vendor.Nvidia:
                    a.AddRange(new[] { "-preset", "p5", "-tune", "hq", "-rc", "vbr", "-spatial-aq", "1" });
                    break;
                default:
                    a.AddRange(SoftPreset(name, null));
                    break;
            }
            a.AddRange(rate);
            Tags(c, a);
            return a;
        }

        public List<string> Quality(Codec c, int qp)
        {
            string name = Name(c);
            var a = new List<string> { "-c:v", name };
            switch (Kind(c))
            {
                case Vendor.Amd:
                    a.AddRange(new[] { "-usage", "transcoding", "-quality", "quality", "-rc", "cqp", "-qp_i", N(qp), "-qp_p", N(qp) });
                    if (c == Codec.H264) a.AddRange(new[] { "-qp_b", N(qp + 2) });
                    break;
                case Vendor.Nvidia:
                    a.AddRange(new[] { "-preset", "p5", "-tune", "hq", "-rc", "constqp", "-qp", N(qp), "-spatial-aq", "1" });
                    break;
                default:
                    a.AddRange(SoftPreset(name, qp));
                    break;
            }
            Tags(c, a);
            return a;
        }

        List<string> SoftPreset(string name, int? qp)
        {
            string speed = SoftwareForTests ? "ultrafast" : "medium";
            var a = new List<string>();
            if (name == "libx264") a.AddRange(new[] { "-preset", speed });
            else if (name == "libx265") a.AddRange(new[] { "-preset", speed, "-x265-params", "log-level=error" });
            else if (name == "libsvtav1") a.AddRange(new[] { "-preset", SoftwareForTests ? "12" : "8" });
            else if (name == "libaom-av1") a.AddRange(new[] { "-cpu-used", SoftwareForTests ? "8" : "6", "-row-mt", "1" });
            if (qp == null) return a;
            int q = qp.Value;
            if (name == "libx264" || name == "libx265") a.AddRange(new[] { "-crf", N(q) });
            else if (name == "libsvtav1") a.AddRange(new[] { "-crf", N(Math.Min(63, q + 8)) });
            else if (name == "libaom-av1") a.AddRange(new[] { "-crf", N(Math.Min(63, q + 8)), "-b:v", "0" });
            else a.AddRange(new[] { "-b:v", q <= 21 ? "12M" : q <= 26 ? "8M" : "5M" });
            return a;
        }

        void Tags(Codec c, List<string> a)
        {
            if (c == Codec.Hevc) a.AddRange(new[] { "-tag:v", "hvc1" });
            if (c == Codec.H264 && !SoftwareForTests && Kind(c) != Vendor.Software) a.AddRange(new[] { "-profile:v", "high" });
        }

        public bool WorksName(string ffmpeg, string name)
        {
            var r = Proc.Run(ffmpeg, new[] { "-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "color=s=640x360:r=30:d=0.2",
                                             "-vf", "format=yuv420p", "-c:v", name, "-f", "null", "-" }, 20000);
            return r.Code == 0;
        }

        public bool Works(string ffmpeg, Codec c)
        {
            return WorksName(ffmpeg, Name(c));
        }
    }
}
