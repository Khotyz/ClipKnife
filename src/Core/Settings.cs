using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ClipKnife.Core
{
    /// <summary>Portable key=value settings, stored next to the executable when possible.</summary>
    public class Settings
    {
        readonly Dictionary<string, string> values = new Dictionary<string, string>();
        string file;

        public static Settings Load(string appDir)
        {
            var s = new Settings();
            string dir = FFmpegSetup.Writable(appDir) ? appDir : FFmpegSetup.DataDir();
            s.file = Path.Combine(dir, "ClipKnife.ini");
            try
            {
                if (File.Exists(s.file))
                    foreach (var line in File.ReadAllLines(s.file, Encoding.UTF8))
                    {
                        int i = line.IndexOf('=');
                        if (i > 0) s.values[line.Substring(0, i)] = line.Substring(i + 1);
                    }
            }
            catch (Exception) { }
            return s;
        }

        public string Get(string key, string fallback) { string v; return values.TryGetValue(key, out v) ? v : fallback; }
        public void Set(string key, string value) { values[key] = value; }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                var lines = new List<string>();
                foreach (var kv in values) lines.Add(kv.Key + "=" + kv.Value);
                File.WriteAllLines(file, lines.ToArray(), Encoding.UTF8);
            }
            catch (Exception) { }
        }
    }
}
