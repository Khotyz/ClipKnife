using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace ClipKnife.Core
{
    public class FFmpegSetup
    {
        public class Build { public string Version, File, Sha256; public string[] Urls; }

        public static readonly Build Pinned = new Build
        {
            Version = "9.0.2",
            File = "ffmpeg-9.0.2-essentials_build.zip",
            Sha256 = "60f467265b1e312373dbcd92200c2618a74850f98d3d078e94296bb3fa2047ba",
            Urls = new[]
            {
                "https://github.com/GyanD/codexffmpeg/releases/download/9.0.2/ffmpeg-9.0.2-essentials_build.zip",
                "https://www.gyan.dev/ffmpeg/builds/packages/ffmpeg-9.0.2-essentials_build.zip"
            }
        };

        public const int DownloadMegabytes = 110;

        public string FFmpeg, FFprobe;
        public bool Found { get { return FFmpeg != null && FFprobe != null; } }

        public static FFmpegSetup LocateOnPath()
        {
            var dirs = new List<string>();
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
                if (d.Trim().Length > 0) dirs.Add(d.Trim().Trim('"'));
            return Find(dirs);
        }

        public static FFmpegSetup InFolder(string folder)
        {
            return string.IsNullOrEmpty(folder) ? new FFmpegSetup() : Find(new List<string> { folder });
        }

        public static FFmpegSetup Locate(string appDir, string custom = null)
        {
            var dirs = new List<string>();
            if (!string.IsNullOrEmpty(custom)) dirs.Add(custom);
            dirs.AddRange(new[] { Path.Combine(appDir, "ffmpeg"), appDir, Path.Combine(DataDir(), "ffmpeg") });
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
                if (d.Trim().Length > 0) dirs.Add(d.Trim().Trim('"'));
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            dirs.Add(Path.Combine(local, @"Microsoft\WinGet\Links"));
            dirs.Add(@"C:\ffmpeg\bin");
            return Find(dirs);
        }

        static FFmpegSetup Find(List<string> dirs)
        {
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

        public static void Download(string appDir, JobContext ctx)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            string root = Writable(appDir) ? appDir : DataDir();
            string target = Path.Combine(root, "ffmpeg");
            Directory.CreateDirectory(target);
            string zip = Path.Combine(target, "download.tmp");
            try
            {
                Exception last = null;
                foreach (var url in Pinned.Urls)
                {
                    try { DownloadFrom(Pinned, url, target, zip, ctx); return; }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception e)
                    {
                        last = e;
                        Log.Error("FFmpeg download from " + url, e);
                        try { File.Delete(zip); } catch (Exception logged) { Log.Error("FFmpegSetup#3", logged); }
                        ctx.Progress(0, "st_downloading");
                    }
                }
                var known = last as UserError;
                throw known ?? new UserError("err_download", last == null ? "" : last.Message);
            }
            finally { try { File.Delete(zip); } catch (Exception logged) { Log.Error("FFmpegSetup#1", logged); } }
        }

        static void DownloadFrom(Build build, string url, string target, string zip, JobContext ctx)
        {
            Fetch(url, zip, ctx);
            if (!Verify(zip, build.Sha256)) throw new UserError("err_download", "SHA-256 mismatch");
            ctx.Progress(100, "st_unpacking");
            Unpack(zip, target);
            File.WriteAllText(Path.Combine(target, "SOURCE.txt"),
                "FFmpeg (GPL build) downloaded by ClipKnife.\r\nVersion: " + build.Version + "\r\nPackage: " + build.File + "\r\nFrom: " + url +
                "\r\nSHA-256: " + build.Sha256 + "\r\nSource code: https://ffmpeg.org/download.html\r\n");
        }

        public static bool Verify(string file, string expected)
        {
            return string.Equals(Sha256(file), expected, StringComparison.OrdinalIgnoreCase);
        }

        public static void Unpack(string zip, string target)
        {
            using (var archive = ZipFile.OpenRead(zip))
            {
                foreach (var e in archive.Entries)
                {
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
