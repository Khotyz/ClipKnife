using System;
using System.Collections.Generic;
using System.IO;

namespace ClipKnife.Core
{
    public class Presets
    {
        static readonly Dictionary<string, string[]> controls = new Dictionary<string, string[]>
        {
            { "Compress", new[] { "CmSize", "CmMB", "CmGB", "CmH264", "CmHevc", "CmAv1", "CmScale", "CmMp4", "CmMkv" } },
            { "Vertical", new[] { "VtZoom", "VtX", "VtY", "VtBlur", "VtBlurBg", "VtBlackBg", "VtH264", "VtHevc", "VtQHigh", "VtQMid", "VtQLow" } },
            { "Trim", new[] { "TrFast", "TrPrecise", "TrH264", "TrHevc", "TrQHigh", "TrQMid", "TrQLow" } },
            { "Crop", new[] { "CrAFree", "CrAOrig", "CrA169", "CrA916", "CrA11", "CrA43", "CrA45", "CrH264", "CrHevc", "CrQHigh", "CrQMid", "CrQLow", "CrMp4", "CrMkv" } },
            { "Gif", new[] { "GfLength", "GfW320", "GfW480", "GfW720", "GfF10", "GfF15", "GfF24" } },
            { "Audio", new[] { "AuMp3", "AuM4a", "AuWav", "AuFlac", "AuOpus", "AuAac", "AuNorm" } },
            { "Convert", new[] { "CvRemux", "CvReencode", "CvMp4", "CvMkv", "CvMov", "CvH264", "CvHevc", "CvQHigh", "CvQMid", "CvQLow",
                                 "CvR0", "CvR1080", "CvR720", "CvR480", "CvF0", "CvF60", "CvF30" } },
            { "Adjust", new[] { "AdSpeed", "AdRot0", "AdRotR", "AdRotL", "AdRot180", "AdMirror", "AdMute", "AdNorm", "AdFadeIn", "AdFadeOut",
                                "AdH264", "AdHevc", "AdQHigh", "AdQMid", "AdQLow" } },
            { "Merge", new[] { "MgH264", "MgHevc", "MgQHigh", "MgQMid", "MgQLow", "MgMp4", "MgMkv" } }
        };

        readonly string file;
        Dictionary<string, Dictionary<string, Dictionary<string, string>>> data;

        public Presets(string folder)
        {
            file = Path.Combine(folder, "clipknife.presets.json");
            Reload();
        }

        public static string[] Controls(string tool)
        {
            string[] v;
            return controls.TryGetValue(tool, out v) ? v : new string[0];
        }

        public void Reload() { data = JsonFile.Read<Dictionary<string, Dictionary<string, Dictionary<string, string>>>>(file); }

        public List<string> Names(string tool)
        {
            var names = new List<string>();
            Dictionary<string, Dictionary<string, string>> set;
            if (data.TryGetValue(tool, out set)) names.AddRange(set.Keys);
            names.Sort(StringComparer.CurrentCultureIgnoreCase);
            return names;
        }

        public string Find(string tool, string name)
        {
            foreach (var n in Names(tool))
                if (string.Equals(n, name, StringComparison.CurrentCultureIgnoreCase)) return n;
            return null;
        }

        public Dictionary<string, string> Get(string tool, string name)
        {
            string found = Find(tool, name);
            return found == null ? null : data[tool][found];
        }

        public bool Put(string tool, string name, Dictionary<string, string> values)
        {
            Reload();
            Remove(tool, name);
            if (!data.ContainsKey(tool)) data[tool] = new Dictionary<string, Dictionary<string, string>>();
            data[tool][name] = values;
            return JsonFile.Write(file, data);
        }

        public bool Delete(string tool, string name)
        {
            Reload();
            Remove(tool, name);
            return JsonFile.Write(file, data);
        }

        void Remove(string tool, string name)
        {
            string found = Find(tool, name);
            if (found != null) data[tool].Remove(found);
        }

        public static void Apply(JobSpec spec, Dictionary<string, string> values)
        {
            Func<string, bool> on = n => { string v; return values.TryGetValue(n, out v) && v == "1"; };
            Action<string, string> copy = (control, option) => { string v; if (values.TryGetValue(control, out v)) spec.Set(option, v); };
            Action<string, string, string> choose = (control, option, value) => { if (on(control)) spec.Set(option, value); };
            Action<string> codec = p => { choose(p + "H264", "codec", "h264"); choose(p + "Hevc", "codec", "hevc"); choose(p + "Av1", "codec", "av1"); };
            Action<string> quality = p => { choose(p + "QHigh", "qp", "20"); choose(p + "QMid", "qp", "24"); choose(p + "QLow", "qp", "29"); };
            Action<string, string> flag = (control, option) => { if (values.ContainsKey(control)) spec.Set(option, on(control)); };
            Action<string> container = p => { choose(p + "Mp4", "container", "mp4"); choose(p + "Mkv", "container", "mkv"); choose(p + "Mov", "container", "mov"); };

            switch (spec.Tool)
            {
                case "Compress":
                    copy("CmSize", "max-size");
                    choose("CmMB", "unit", "mb"); choose("CmGB", "unit", "gb");
                    codec("Cm"); flag("CmScale", "autoscale"); container("Cm");
                    break;
                case "Vertical":
                    copy("VtZoom", "zoom"); copy("VtX", "offset-x"); copy("VtY", "offset-y"); copy("VtBlur", "blur");
                    flag("VtBlackBg", "black"); codec("Vt"); quality("Vt");
                    break;
                case "Trim":
                    flag("TrPrecise", "precise"); codec("Tr"); quality("Tr");
                    break;
                case "Crop":
                    choose("CrA169", "aspect", "16:9"); choose("CrA916", "aspect", "9:16"); choose("CrA11", "aspect", "1:1");
                    choose("CrA43", "aspect", "4:3"); choose("CrA45", "aspect", "4:5");
                    codec("Cr"); quality("Cr"); container("Cr");
                    break;
                case "Gif":
                    copy("GfLength", "length");
                    foreach (var w in new[] { "320", "480", "720" }) choose("GfW" + w, "width", w);
                    foreach (var f in new[] { "10", "15", "24" }) choose("GfF" + f, "fps", f);
                    break;
                case "Audio":
                    foreach (var f in new[] { "Mp3", "M4a", "Wav", "Flac", "Opus", "Aac" }) choose("Au" + f, "format", f.ToLowerInvariant());
                    flag("AuNorm", "normalize");
                    break;
                case "Convert":
                    flag("CvRemux", "remux"); container("Cv"); codec("Cv"); quality("Cv");
                    foreach (var r in new[] { "0", "1080", "720", "480" }) choose("CvR" + r, "max-res", r);
                    foreach (var f in new[] { "0", "60", "30" }) choose("CvF" + f, "max-fps", f);
                    break;
                case "Adjust":
                    copy("AdSpeed", "speed"); copy("AdFadeIn", "fade-in"); copy("AdFadeOut", "fade-out");
                    choose("AdRot0", "rotate", "none"); choose("AdRotR", "rotate", "right"); choose("AdRotL", "rotate", "left"); choose("AdRot180", "rotate", "half");
                    flag("AdMirror", "mirror"); flag("AdMute", "mute"); flag("AdNorm", "normalize"); codec("Ad"); quality("Ad");
                    break;
                case "Merge":
                    codec("Mg"); quality("Mg"); container("Mg");
                    break;
            }
        }
    }
}
