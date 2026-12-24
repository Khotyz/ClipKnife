using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ClipKnife.Core
{
    public class Settings
    {
        readonly Dictionary<string, string> values = new Dictionary<string, string>();
        string file;

        public string Folder { get { return Path.GetDirectoryName(file); } }

        public static Settings Load(string appDir)
        {
            var s = new Settings();
            string dir = FFmpegSetup.Writable(appDir) ? appDir : FFmpegSetup.DataDir();
            s.file = Path.Combine(Path.GetFullPath(dir), "ClipKnife.ini");
            try
            {
                if (File.Exists(s.file))
                {
                    var loaded = FromLines(File.ReadAllLines(s.file, Encoding.UTF8));
                    foreach (var kv in loaded.values) s.values[kv.Key] = kv.Value;
                }
                else s.values["settings_version"] = SchemaVersion.ToString();
            }
            catch (Exception logged) { Log.Error("Settings#1", logged); }
            s.Migrate();
            return s;
        }

        public const int SchemaVersion = 2;
        static readonly string[] flags = { "auto_update", "driver_prompt", "shell_menu", "shell_win11" };

        public static Settings FromLines(IEnumerable<string> lines)
        {
            var s = new Settings();
            foreach (var line in lines)
            {
                int i = line.IndexOf('=');
                if (i > 0) s.values[line.Substring(0, i)] = line.Substring(i + 1);
            }
            s.Migrate();
            return s;
        }

        public bool Migrate()
        {
            int from;
            if (!int.TryParse(Get("settings_version", "1"), out from)) from = 1;
            if (from >= SchemaVersion) return false;
            foreach (var key in flags)
            {
                string v;
                if (!values.TryGetValue(key, out v)) continue;
                v = v.Trim().ToLowerInvariant();
                values[key] = v == "1" || v == "true" || v == "yes" || v == "on" ? "1" : "0";
            }
            foreach (var key in new List<string>(values.Keys))
                if (key.StartsWith("enc_cache")) values.Remove(key);
            values["settings_version"] = SchemaVersion.ToString();
            return true;
        }

        public bool Has(string key) { return values.ContainsKey(key); }

        bool Flag(string key, bool fallback) { string v; return values.TryGetValue(key, out v) ? v == "1" : fallback; }
        void SetFlag(string key, bool value) { values[key] = value ? "1" : "0"; }

        public string Tool { get { return Get("tool", "Compress"); } set { Set("tool", value); } }
        public string Language { get { return Get("language", null); } set { Set("language", value); } }
        public static readonly string[] Themes = { "system", "light", "dark" };
        public string Theme
        {
            get { string v = Get("theme", "system"); return Array.IndexOf(Themes, v) >= 0 ? v : "system"; }
            set { Set("theme", Array.IndexOf(Themes, value) >= 0 ? value : "system"); }
        }
        public string Encoder { get { return Get("encoder", "auto"); } set { Set("encoder", value); } }
        public string FFmpegPath { get { return Get("ffmpeg_path", ""); } set { Set("ffmpeg_path", value); } }
        public string SkippedUpdate { get { return Get("skipped_update", ""); } set { Set("skipped_update", value); } }
        public bool AutoUpdate { get { return Flag("auto_update", true); } set { SetFlag("auto_update", value); } }
        public bool Notify { get { return Flag("notify", true); } set { SetFlag("notify", value); } }
        public bool DriverPrompt { get { return Flag("driver_prompt", true); } set { SetFlag("driver_prompt", value); } }
        public bool ShellMenu { get { return Flag("shell_menu", false); } set { SetFlag("shell_menu", value); } }
        public bool ShellWindows11 { get { return Flag("shell_win11", false); } set { SetFlag("shell_win11", value); } }
        public bool ShellMenuAnswered { get { return Has("shell_menu"); } }
        public bool ShellWindows11Answered { get { return Has("shell_win11"); } }
        public bool ShellVerb(string tool) { return Flag("shell_" + tool, true); }
        public void SetShellVerb(string tool, bool value) { SetFlag("shell_" + tool, value); }
        public string EncoderCacheKey { get { return Get("enc_cache_key", ""); } }
        public string EncoderCacheData { get { return Get("enc_cache", ""); } }
        public string EncoderCacheStamp { get { return Get("enc_cache_at", ""); } }
        public void SetEncoderCache(string key, string data, string stamp) { Set("enc_cache_key", key); Set("enc_cache", data); Set("enc_cache_at", stamp); }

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
            catch (Exception logged) { Log.Error("Settings#2", logged); }
        }
    }
}
