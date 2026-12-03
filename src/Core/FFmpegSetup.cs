using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace ClipKnife.Core
{
    /// <summary>Finds FFmpeg, or downloads an LGPL build into the application folder.</summary>
    public class FFmpegSetup
    {
        const string BaseUrl = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/";
        public string FFmpeg, FFprobe;
        public bool Found { get { return FFmpeg != null && FFprobe != null; } }

        public static FFmpegSetup Locate(string appDir)
        {
            var dirs = new List<string> { Path.Combine(appDir, "ffmpeg"), appDir, Path.Combine(DataDir(), "ffmpeg") };
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
                if (d.Trim().Length > 0) dirs.Add(d.Trim().Trim('"'));
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            dirs.Add(Path.Combine(local, @"Microsoft\WinGet\Links"));
            dirs.Add(@"C:\ffmpeg\bin");
            string ext = Path.DirectorySeparatorChar == '\\' ? ".exe" : "";
            foreach (var d in dirs)
            {
                try
                {
                    string a = Path.Combine(d, "ffmpeg" + ext), b = Path.Combine(d, "ffprobe" + ext);
                    if (File.Exists(a) && File.Exists(b)) return new FFmpegSetup { FFmpeg = a, FFprobe = b };
                }
                catch (ArgumentException) { }
            }
            return new FFmpegSetup();
        }

        public static string DataDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClipKnife");
        }

        public static bool Writable(string dir)
        {
            try
            {
                string f = Path.Combine(dir, ".write_test_" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(f, "");
                File.Delete(f);
                return true;
            }
            catch (Exception) { return false; }
        }

        /// <summary>Downloads, verifies (SHA-256) and unpacks FFmpeg.</summary>
        public static void Download(string appDir, JobContext ctx)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            string root = Writable(appDir) ? appDir : DataDir();
            string target = Path.Combine(root, "ffmpeg");
            Directory.CreateDirectory(target);
            string zip = Path.Combine(target, "download.tmp");
            try
            {
                string sums;
                using (var wc = new WebClient()) sums = wc.DownloadString(BaseUrl + "checksums.sha256");
                string package, hash;
                if (!PickPackage(sums, out package, out hash)) throw new UserError("err_download", "No matching package in checksums.sha256");

                Fetch(BaseUrl + package, zip, ctx);
                if (!string.Equals(Sha256(zip), hash, StringComparison.OrdinalIgnoreCase))
                    throw new UserError("err_download", "SHA-256 mismatch");

                ctx.Progress(100, "st_unpacking");
                Unpack(zip, target);
                File.WriteAllText(Path.Combine(target, "SOURCE.txt"),
                    "FFmpeg (LGPL build) downloaded by ClipKnife.\r\nPackage: " + package + "\r\nFrom: " + BaseUrl + package +
                    "\r\nSHA-256: " + hash + "\r\nBuild scripts: https://github.com/BtbN/FFmpeg-Builds\r\nSource code: https://ffmpeg.org/download.html\r\n");
            }
            finally { try { File.Delete(zip); } catch (Exception) { } }
        }

        /// <summary>
        /// Picks the newest stable LGPL build listed in checksums.sha256. Old branches are retired
        /// over time, so no version number is hard-coded; "master" is the last resort.
        /// </summary>
        public static bool PickPackage(string checksums, out string package, out string hash)
        {
            package = hash = null;
            Version best = null;
            foreach (var line in checksums.Split('\n'))
            {
                var parts = line.Trim().Split(new[] { ' ', '*' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2) continue;
                var m = Regex.Match(parts[1], @"^ffmpeg-n(\d+\.\d+)-latest-win64-lgpl-\1\.zip$");
                Version v;
                if (m.Success) v = new Version(m.Groups[1].Value);
                else if (parts[1] == "ffmpeg-master-latest-win64-lgpl.zip") v = new Version(0, 0);
                else continue;
                if (best == null || v > best) { best = v; hash = parts[0]; package = parts[1]; }
            }
            return package != null;
        }

        public static void Unpack(string zip, string target)
        {
            using (var archive = ZipFile.OpenRead(zip))
            {
                foreach (var e in archive.Entries)
                {
                    // Only a fixed set of file names is extracted, flattened into the target folder.
                    if (e.Name == "ffmpeg.exe" || e.Name == "ffprobe.exe" || e.Name == "LICENSE.txt")
                        e.ExtractToFile(Path.Combine(target, e.Name), true);
                }
            }
            if (!File.Exists(Path.Combine(target, "ffmpeg.exe"))) throw new UserError("err_download", "ffmpeg.exe not found in package");
        }

        static void Fetch(string url, string file, JobContext ctx)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "ClipKnife";
            using (var response = request.GetResponse())
            using (var input = response.GetResponseStream())
            using (var output = File.Create(file))
            {
                var buffer = new byte[81920];
                long done = 0, total = response.ContentLength;
                int n, last = -1;
                while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ctx.ThrowIfCancelled();
                    output.Write(buffer, 0, n);
                    done += n;
                    int pct = total > 0 ? (int)(done * 100 / total) : 0;
                    if (pct != last) { last = pct; ctx.Progress(pct, "st_downloading"); }
                }
            }
        }

        public static string Sha256(string file)
        {
            using (var sha = SHA256.Create())
            using (var s = File.OpenRead(file))
                return BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "");
        }
    }
}
