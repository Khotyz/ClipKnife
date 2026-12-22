using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace ClipKnife.Core
{
    public class Release { public Version Version; public string Tag, ExeUrl, Sha256, PageUrl; }

    public static class Updater
    {
        public const string Asset = "ClipKnife-Portable.exe";

        public static Version ParseVersion(string tag)
        {
            var m = Regex.Match(tag ?? "", @"^(?:v\.?)?(\d+)\.(\d+)(?:\.(\d+))?$");
            if (!m.Success) return null;
            return new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0);
        }

        public static Release Parse(string json, string current)
        {
            var root = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
            if (root == null || !root.ContainsKey("tag_name")) return null;
            var r = new Release { Tag = root["tag_name"] as string, PageUrl = root.ContainsKey("html_url") ? root["html_url"] as string : null };
            r.Version = ParseVersion(r.Tag);
            var mine = ParseVersion(current);
            if (r.Version == null || mine == null || r.Version <= mine || !root.ContainsKey("assets")) return null;
            foreach (Dictionary<string, object> a in (IEnumerable)root["assets"])
            {
                string name = a["name"] as string, url = a["browser_download_url"] as string;
                if (url == null || !url.StartsWith("https://")) continue;
                if (name != Asset || !a.ContainsKey("digest")) continue;
                var digest = Regex.Match(a["digest"] as string ?? "", "^sha256:([0-9a-fA-F]{64})$");
                if (!digest.Success) continue;
                r.ExeUrl = url;
                r.Sha256 = digest.Groups[1].Value;
            }
            return r.ExeUrl != null ? r : null;
        }

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var wc = new WebClient { Encoding = Encoding.UTF8 };
            wc.Headers[HttpRequestHeader.UserAgent] = "ClipKnife";
            return wc;
        }

        public static Release Check(string repository, string current)
        {
            if (!Regex.IsMatch(repository ?? "", @"^[\w.-]+/[\w.-]+$")) return null;
            using (var wc = Client())
                return Parse(wc.DownloadString("https://api.github.com/repos/" + repository + "/releases/latest"), current);
        }

        const int SelfTestTimeoutMs = 20000;
        const long SpaceMargin = 2;

        public static void Apply(Release r, string exePath, JobContext ctx)
        {
            string fresh = exePath + ".new", old = exePath + ".old";
            try
            {
                ctx.Progress(0, "st_updating");
                CheckSpace(exePath);
                try { using (var wc = Client()) wc.DownloadFile(r.ExeUrl, fresh); }
                catch (IOException e) { throw new UserError("err_update", e.Message); }
                if (!string.Equals(r.Sha256, FFmpegSetup.Sha256(fresh), StringComparison.OrdinalIgnoreCase))
                    throw new UserError("err_update", "SHA-256 mismatch");
                ctx.ThrowIfCancelled();
                if (!SelfTest(fresh, r.Version.ToString(3))) throw new UserError("err_update", "The downloaded version failed its start-up check");
                Swap(exePath, fresh, old);
                File.WriteAllText(PendingFile(exePath), "0");
                Log.Info("Updated to " + r.Version);
            }
            catch (Exception e) { if (!(e is OperationCanceledException)) Log.Error("Updater.Apply", e); throw; }
            finally { try { File.Delete(fresh); } catch (Exception logged) { Log.Error("Updater#1", logged); } }
        }

        static void CheckSpace(string exePath)
        {
            try
            {
                var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(exePath)));
                if (drive.AvailableFreeSpace < new FileInfo(exePath).Length * SpaceMargin + 1024 * 1024) throw new UserError("err_update", "Not enough free disk space");
            }
            catch (UserError) { throw; }
            catch (Exception logged) { Log.Error("Updater#2", logged); }
        }

        public static bool SelfTest(string exe, string expected)
        {
            try
            {
                var result = Proc.Run(exe, new[] { SelfTestFlag, expected }, SelfTestTimeoutMs);
                return result.Code == 0;
            }
            catch (Exception e) { Log.Error("Updater.SelfTest", e); return false; }
        }

        public const string SelfTestFlag = "--self-test";

        public static string PendingFile(string exePath) { return exePath + ".pending"; }

        public static void Swap(string exePath, string fresh, string old)
        {
            try { if (File.Exists(old)) File.Delete(old); }
            catch (Exception e) { throw new UserError("err_update", "Cannot replace the previous backup: " + e.Message); }
            File.Move(exePath, old);
            try { File.Move(fresh, exePath); }
            catch (Exception e) { Log.Error("Updater.Swap", e); File.Move(old, exePath); throw new UserError("err_update", e.Message); }
        }

        public static bool Rollback(string exePath)
        {
            string old = exePath + ".old", bad = exePath + ".bad";
            try
            {
                if (!File.Exists(old)) return false;
                if (File.Exists(bad)) File.Delete(bad);
                File.Move(exePath, bad);
                File.Move(old, exePath);
                try { File.Delete(PendingFile(exePath)); } catch (Exception logged) { Log.Error("Updater#3", logged); }
                Log.Warn("Rolled back to the previous version");
                return true;
            }
            catch (Exception e) { Log.Error("Updater.Rollback", e); return false; }
        }

        public static bool NeedsRollback(string exePath)
        {
            string pending = PendingFile(exePath);
            try
            {
                if (!File.Exists(pending)) return false;
                if (!File.Exists(exePath + ".old")) { File.Delete(pending); return false; }
                if (File.ReadAllText(pending).Trim() != "0") return true;
                File.WriteAllText(pending, "1");
            }
            catch (Exception e) { Log.Error("Updater.NeedsRollback", e); }
            return false;
        }

        public static void Confirm(string exePath)
        {
            foreach (var f in new[] { PendingFile(exePath), exePath + ".old", exePath + ".bad" })
                try { if (File.Exists(f)) File.Delete(f); } catch (Exception logged) { Log.Error("Updater#4", logged); }
        }
    }
}
