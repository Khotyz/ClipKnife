using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ClipKnife.Core
{
    /// <summary>Settings of one caption export, sent by the studio page. Geometry is computed in studio.js.</summary>
    public class ExportRequest
    {
        public double start { get; set; }
        public double end { get; set; }
        public double fps { get; set; }
        public int cx { get; set; }
        public int cy { get; set; }
        public int cw { get; set; }
        public int ch { get; set; }
        public int ow { get; set; }
        public int oh { get; set; }
        public int fw { get; set; }
        public int fh { get; set; }
        public int x { get; set; }
        public int y { get; set; }
        public bool blurBackground { get; set; }
        public int blur { get; set; }
        public string codec { get; set; }
        public int qp { get; set; }

        static bool In(double v, double min, double max) { return v >= min && v <= max; }

        public void Validate(MediaInfo m)
        {
            bool ok = In(start, 0, m.Duration) && In(end, start + 0.05, m.Duration + 0.5) && In(fps, 1, 60) &&
                In(cw, 16, m.Width) && In(ch, 16, m.Height) && In(cx, 0, m.Width - cw) && In(cy, 0, m.Height - ch) &&
                In(ow, 64, 7680) && In(oh, 64, 7680) && ow % 2 == 0 && oh % 2 == 0 &&
                In(fw, 16, 16000) && In(fh, 16, 16000) && In(x, -16000, 16000) && In(y, -16000, 16000) &&
                In(blur, 0, 60) && In(qp, 14, 40);
            if (!ok) throw new UserError("err_number");
        }

        public string Filter()
        {
            var c = CultureInfo.InvariantCulture;
            string bg = blurBackground
                ? string.Format(c, "scale={0}:{1}:force_original_aspect_ratio=increase,crop={0}:{1},gblur=sigma={2}", ow, oh, blur)
                : string.Format(c, "scale={0}:{1},drawbox=c=black:t=fill", ow, oh);
            return string.Format(c,
                "[0:V:0]fps={0},crop={1}:{2}:{3}:{4}:exact=1,setsar=1,split[a][b];[a]{5}[bg];[b]scale={6}:{7}:flags=lanczos[fg];" +
                "[bg][fg]overlay={8}:{9}[base];[base][1:v]overlay=0:0:eof_action=pass,format=yuv420p,setsar=1[v]",
                Fmt.N(fps), cw, ch, cx, cy, bg, fw, fh, x, y);
        }
    }

    /// <summary>
    /// A tiny local web server behind the caption studio. The page draws the captions with
    /// JavaScript and posts them back as transparent PNG frames, which FFmpeg lays over the video,
    /// so the export matches the preview exactly.
    /// </summary>
    public class StudioServer : IDisposable
    {
        readonly HttpListener listener = new HttpListener();
        readonly string token = Guid.NewGuid().ToString("N");
        readonly Func<string, Stream> asset;
        readonly string ffmpeg;
        readonly Encoders encoders;
        readonly MediaInfo video;
        readonly object gate = new object();
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
        string proxy, output, temp;
        Process export;
        Task<string> exportErrors;

        public string Language = "en";
        public string Url { get; private set; }
        public string LastOutput { get; private set; }

        public StudioServer(string ffmpeg, Encoders encoders, MediaInfo video, Func<string, Stream> asset)
        {
            this.ffmpeg = ffmpeg; this.encoders = encoders; this.video = video; this.asset = asset;
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            // "localhost" prefixes do not require administrator rights and are not reachable from the network.
            listener.Prefixes.Add("http://localhost:" + port + "/");
            listener.Start();
            Url = "http://localhost:" + port + "/?t=" + token;
            var thread = new Thread(Loop) { IsBackground = true };
            thread.Start();
        }

        void Loop()
        {
            while (listener.IsListening)
            {
                HttpListenerContext c;
                try { c = listener.GetContext(); }
                catch (Exception) { return; }
                ThreadPool.QueueUserWorkItem(_ => Serve(c));
            }
        }

        void Serve(HttpListenerContext c)
        {
            try
            {
                string path = c.Request.Url.AbsolutePath;
                if (path == "/" || path == "/studio.js" || path == "/presets.js" || path == "/studio.css")
                {
                    string name = path == "/" ? "index.html" : path.Substring(1);
                    string type = name.EndsWith(".js") ? "text/javascript" : name.EndsWith(".css") ? "text/css" : "text/html";
                    using (var s = asset(name)) { c.Response.ContentType = type + "; charset=utf-8"; s.CopyTo(c.Response.OutputStream); }
                }
                else if (c.Request.QueryString["t"] != token) c.Response.StatusCode = 403;
                else if (path == "/media") SendFile(c, proxy ?? video.Path);
                else if (path == "/api/state") Reply(c, State());
                else if (c.Request.HttpMethod != "POST") c.Response.StatusCode = 405;
                else if (path == "/api/proxy") { MakeProxy(); Reply(c, new { ok = true }); }
                else if (path == "/api/project") { File.WriteAllText(ProjectPath, Body(c), Encoding.UTF8); Reply(c, new { ok = true }); }
                else if (path == "/api/export/start") { Reply(c, new { output = StartExport(json.Deserialize<ExportRequest>(Body(c))) }); }
                else if (path == "/api/export/frame") { Frame(c.Request.InputStream); Reply(c, new { ok = true }); }
                else if (path == "/api/export/finish") Reply(c, Finish());
                else if (path == "/api/export/cancel") { Cancel(); Reply(c, new { ok = true }); }
                else if (path == "/api/reveal")
                {
                    if (LastOutput != null && File.Exists(LastOutput)) Process.Start("explorer.exe", "/select,\"" + LastOutput + "\"");
                    Reply(c, new { ok = true });
                }
                else c.Response.StatusCode = 404;
            }
            catch (Exception e)
            {
                var known = e as UserError;
                try { c.Response.StatusCode = 500; Reply(c, new { error = known != null ? Strings.Get(known.Message) + " " + known.Detail : e.Message }); }
                catch (Exception) { }
            }
            finally { try { c.Response.Close(); } catch (Exception) { } }
        }

        static string Body(HttpListenerContext c)
        {
            using (var r = new StreamReader(c.Request.InputStream, Encoding.UTF8)) return r.ReadToEnd();
        }

        void Reply(HttpListenerContext c, object value)
        {
            var bytes = Encoding.UTF8.GetBytes(json.Serialize(value));
            c.Response.ContentType = "application/json; charset=utf-8";
            c.Response.OutputStream.Write(bytes, 0, bytes.Length);
        }

        string ProjectPath { get { return video.Path + ".clipknife.json"; } }

        object State()
        {
            string srt = Path.ChangeExtension(video.Path, ".srt");
            return new
            {
                language = Language,
                name = Path.GetFileName(video.Path),
                duration = video.Duration, width = video.Width, height = video.Height, fps = video.Fps,
                srt = File.Exists(srt) ? ReadSubtitles(srt) : null,
                project = File.Exists(ProjectPath) ? File.ReadAllText(ProjectPath, Encoding.UTF8) : null
            };
        }

        /// <summary>Many SRT files are saved as Windows-1252 instead of UTF-8.</summary>
        static string ReadSubtitles(string file)
        {
            var bytes = File.ReadAllBytes(file);
            try { return new UTF8Encoding(false, true).GetString(bytes); }
            catch (DecoderFallbackException) { return Encoding.GetEncoding(1252).GetString(bytes); }
        }

        /// <summary>Range requests are required for seeking in the browser player.</summary>
        static void SendFile(HttpListenerContext c, string file)
        {
            using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long from = 0, to = f.Length - 1;
                string range = c.Request.Headers["Range"];
                if (range != null && range.StartsWith("bytes="))
                {
                    var p = range.Substring(6).Split(',')[0].Split('-');
                    long a, b;
                    if (long.TryParse(p[0], out a)) { from = a; if (p.Length > 1 && long.TryParse(p[1], out b)) to = Math.Min(b, to); }
                    else if (p.Length > 1 && long.TryParse(p[1], out b)) from = Math.Max(0, f.Length - b);
                    if (from > to) { c.Response.StatusCode = 416; return; }
                    c.Response.StatusCode = 206;
                    c.Response.Headers["Content-Range"] = "bytes " + from + "-" + to + "/" + f.Length;
                }
                string ext = Path.GetExtension(file).ToLowerInvariant();
                c.Response.ContentType = ext == ".webm" ? "video/webm" : "video/mp4";
                c.Response.Headers["Accept-Ranges"] = "bytes";
                c.Response.ContentLength64 = to - from + 1;
                f.Position = from;
                var buffer = new byte[65536];
                long left = to - from + 1;
                int n;
                while (left > 0 && (n = f.Read(buffer, 0, (int)Math.Min(buffer.Length, left))) > 0)
                {
                    c.Response.OutputStream.Write(buffer, 0, n);
                    left -= n;
                }
            }
        }

        /// <summary>Makes a small H.264 copy for formats the browser cannot play (HEVC, MKV, AVI...).</summary>
        void MakeProxy()
        {
            lock (gate)
            {
                if (proxy != null) return;
                string file = Path.Combine(Path.GetTempPath(), "clipknife_proxy_" + token + ".mp4");
                var a = new List<string> { "-i", video.Path, "-map", "0:V:0", "-map", "0:a:0?", "-vf", "scale='min(960,iw)':-2,format=yuv420p" };
                a.AddRange(encoders.Quality(Codec.H264, 28));
                a.AddRange(new[] { "-c:a", "aac", "-movflags", "+faststart", file });
                var r = Proc.Encode(ffmpeg, a, video.Duration, "", new JobContext());
                if (r.Code != 0) throw new UserError("err_ffmpeg", r.Error);
                proxy = file;
            }
        }

        string StartExport(ExportRequest q)
        {
            lock (gate)
            {
                Cancel();
                q.Validate(video);
                string dir = Path.GetDirectoryName(video.Path), name = Path.GetFileNameWithoutExtension(video.Path) + "_captioned";
                output = Path.Combine(dir, name + ".mp4");
                for (int i = 2; File.Exists(output); i++) output = Path.Combine(dir, name + "_" + i + ".mp4");
                temp = Path.Combine(dir, ".clipknife_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".mp4");
                var a = new List<string> { "-hide_banner", "-loglevel", "error", "-nostats", "-y",
                    "-ss", Fmt.N(q.start), "-i", video.Path,
                    "-f", "image2pipe", "-framerate", Fmt.N(q.fps), "-c:v", "png", "-i", "pipe:0",
                    "-filter_complex", q.Filter(), "-map", "[v]", "-map", "0:a:0?" };
                a.AddRange(encoders.Quality(q.codec == "hevc" ? Codec.Hevc : Codec.H264, q.qp));
                a.AddRange(new[] { "-c:a", "aac", "-b:a", "192k", "-t", Fmt.N(q.end - q.start), "-movflags", "+faststart", temp });
                export = Proc.Start(ffmpeg, a, true);
                export.StandardOutput.ReadToEndAsync();
                exportErrors = export.StandardError.ReadToEndAsync();
                return output;
            }
        }

        void Frame(Stream png)
        {
            var data = new MemoryStream();
            png.CopyTo(data);
            lock (gate)
            {
                if (export == null) throw new UserError("st_cancelled");
                try { data.WriteTo(export.StandardInput.BaseStream); export.StandardInput.BaseStream.Flush(); }
                catch (IOException)
                {
                    // FFmpeg may close the pipe once it has all the video it needs.
                    if (export.HasExited && export.ExitCode != 0) throw new UserError("err_ffmpeg", exportErrors.Result);
                }
            }
        }

        object Finish()
        {
            lock (gate)
            {
                if (export == null) throw new UserError("st_cancelled");
                try { export.StandardInput.Close(); } catch (IOException) { }
                if (!export.WaitForExit(600000) || export.ExitCode != 0 || !File.Exists(temp))
                {
                    string detail = export.HasExited ? exportErrors.Result : "";
                    Cancel();
                    throw new UserError("err_ffmpeg", detail);
                }
                File.Move(temp, output);
                export.Dispose(); export = null;
                LastOutput = output;
                return new { output, bytes = new FileInfo(output).Length };
            }
        }

        public bool Exporting { get { return export != null; } }

        public void Cancel()
        {
            lock (gate)
            {
                if (export == null) return;
                try { if (!export.HasExited) { export.Kill(); export.WaitForExit(); } } catch (Exception) { }
                export.Dispose(); export = null;
                try { File.Delete(temp); } catch (Exception) { }
            }
        }

        public void Dispose()
        {
            Cancel();
            try { listener.Close(); } catch (Exception) { }
            if (proxy != null) try { File.Delete(proxy); } catch (Exception) { }
        }
    }
}
