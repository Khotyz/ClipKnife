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

    /// <summary>Self-update from the latest published GitHub release.</summary>
    public static class Updater
    {
        public const string Asset = "ClipKnife-Portable.exe";

        public static Version ParseVersion(string tag)
        {
            var m = Regex.Match(tag ?? "", @"^(?:v\.?)?(\d+)\.(\d+)(?:\.(\d+))?$");
            if (!m.Success) return null;
            return new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0);
        }

        /// <summary>
        /// Returns the release if it is newer than the current version and has the portable executable.
        /// The checksum is the "digest" GitHub publishes for every release asset.
        /// </summary>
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

        /// <summary>
        /// Downloads and verifies the new executable, then swaps it in. Windows allows renaming a
        /// running executable, so the old one becomes ".old" and is deleted on the next start.
        /// </summary>
        public static void Apply(Release r, string exePath, JobContext ctx)
        {
            string fresh = exePath + ".new", old = exePath + ".old";
            try
            {
                ctx.Progress(0, "st_updating");
                using (var wc = Client()) wc.DownloadFile(r.ExeUrl, fresh);
                if (!string.Equals(r.Sha256, FFmpegSetup.Sha256(fresh), StringComparison.OrdinalIgnoreCase))
                    throw new UserError("err_update", "SHA-256 mismatch");
                ctx.ThrowIfCancelled();
                Swap(exePath, fresh, old);
            }
            finally { try { File.Delete(fresh); } catch (Exception) { } }
        }

        public static void Swap(string exePath, string fresh, string old)
        {
            if (File.Exists(old)) File.Delete(old);
            File.Move(exePath, old);
            try { File.Move(fresh, exePath); }
            catch (Exception) { File.Move(old, exePath); throw; }
        }
    }
}
