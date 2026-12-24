using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ClipKnife.Core
{
    public class CutRequest
    {
        public double start { get; set; }
        public double end { get; set; }
        public double fps { get; set; }
    }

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
        public bool normalize { get; set; }
        public bool denoise { get; set; }
        public int[][] cuts { get; set; }

        public bool Cutting { get { return cuts != null && cuts.Length > 0; } }

        public double Seconds
        {
            get
            {
                if (!Cutting) return end - start;
                long frames = 0;
                foreach (var c in cuts) frames += c[1];
                return frames / fps;
            }
        }

        static string P(double v) { return v.ToString("0.######", CultureInfo.InvariantCulture); }

        public static Codec CodecOf(string value)
        {
            return value == "hevc" ? Codec.Hevc : value == "av1" ? Codec.Av1 : Codec.H264;
        }

        static bool In(double v, double min, double max) { return v >= min && v <= max; }

        public void Validate(MediaInfo m)
        {
            bool ok = In(start, 0, m.Duration) && In(end, start + 0.05, m.Duration + 0.5) && In(fps, 1, 60) &&
                In(cw, 16, m.Width) && In(ch, 16, m.Height) && In(cx, 0, m.Width - cw) && In(cy, 0, m.Height - ch) &&
                In(ow, 64, 7680) && In(oh, 64, 7680) && ow % 2 == 0 && oh % 2 == 0 &&
                In(fw, 16, 16000) && In(fh, 16, 16000) && In(x, -16000, 16000) && In(y, -16000, 16000) &&
                In(blur, 0, 60) && In(qp, 14, 40) && (codec == "h264" || codec == "hevc" || codec == "av1");
            if (ok && Cutting)
            {
                int last = 0, limit = (int)Math.Ceiling(m.Duration * fps) + 1;
                ok = cuts.Length <= 200;
                foreach (var c in cuts)
                {
                    if (!ok) break;
                    ok = c != null && c.Length == 2 && c[0] >= last && c[1] >= 1 && c[0] + c[1] <= limit;
                    if (ok) last = c[0] + c[1];
                }
            }
            if (!ok) throw new UserError("err_number");
        }

        public List<string> AudioFilters()
        {
            var list = new List<string>();
            if (denoise) list.Add(Silence.Denoise);
            if (normalize) list.Add(Silence.Loudnorm);
            return list;
        }

        string CutGraph(bool withAudio)
        {
            int n = cuts.Length;
            var sb = new StringBuilder();
            sb.Append("[0:V:0]fps=").Append(Fmt.N(fps));
            if (n > 1)
            {
                sb.Append(",split=").Append(n);
                for (int i = 0; i < n; i++) sb.Append("[s").Append(i).Append("]");
                sb.Append(";");
            }
            else sb.Append(",");
            var join = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                if (n > 1) sb.Append("[s").Append(i).Append("]");
                sb.Append("trim=start_frame=").Append(cuts[i][0]).Append(":end_frame=").Append(cuts[i][0] + cuts[i][1]).Append(",setpts=PTS-STARTPTS");
                sb.Append(n > 1 ? "[v" + i + "];" : "[cv];");
                join.Append("[v").Append(i).Append("]");
            }
            if (n > 1) sb.Append(join).Append("concat=n=").Append(n).Append(":v=1:a=0[cv];");
            if (withAudio)
            {
                var ajoin = new StringBuilder();
                for (int i = 0; i < n; i++)
                {
                    sb.Append("[0:a:0]atrim=start=").Append(P(cuts[i][0] / fps)).Append(":duration=").Append(P(cuts[i][1] / fps)).Append(",asetpts=PTS-STARTPTS");
                    sb.Append(n > 1 ? "[a" + i + "];" : "[ca];");
                    ajoin.Append("[a").Append(i).Append("]");
                }
                if (n > 1) sb.Append(ajoin).Append("concat=n=").Append(n).Append(":v=0:a=1[ca];");
                var chain = AudioFilters();
                sb.Append("[ca]").Append(chain.Count > 0 ? string.Join(",", chain.ToArray()) : "anull").Append("[ao];");
            }
            return sb.ToString();
        }

        public string Filter(bool withAudio)
        {
            var c = CultureInfo.InvariantCulture;
            string head = Cutting ? CutGraph(withAudio) + "[cv]" : "[0:V:0]fps=" + Fmt.N(fps) + ",";
            string bg = blurBackground
                ? string.Format(c, "scale={0}:{1}:force_original_aspect_ratio=increase,crop={0}:{1},gblur=sigma={2}", ow, oh, blur)
                : string.Format(c, "scale={0}:{1},drawbox=c=black:t=fill", ow, oh);
            return string.Format(c,
                "{10}crop={1}:{2}:{3}:{4}:exact=1,setsar=1,split[a][b];[a]{5}[bg];[b]scale={6}:{7}:flags=lanczos[fg];" +
                "[bg][fg]overlay={8}:{9}[base];[base][1:v]overlay=0:0:eof_action=pass,format=yuv420p,setsar=1[v]",
                Fmt.N(fps), cw, ch, cx, cy, bg, fw, fh, x, y, head);
        }
    }

    public static class LocalGuard
    {
        public const string Csp = "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; media-src 'self' blob:; font-src 'self' data: blob:; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

        public static string NewToken()
        {
            var bytes = new byte[24];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }

        public static bool TokenMatches(string given, string expected)
        {
            if (given == null || expected == null) return false;
            int diff = given.Length ^ expected.Length;
            for (int i = 0; i < expected.Length; i++)
                diff |= (i < given.Length ? given[i] : 0) ^ expected[i];
            return diff == 0;
        }

        public static bool HostAllowed(string host, int port)
        {
            return host == "127.0.0.1:" + port;
        }

        public static bool OriginAllowed(string origin, int port)
        {
            return string.IsNullOrEmpty(origin) || origin == "http://127.0.0.1:" + port;
        }
    }

    public class StudioServer : IDisposable
    {
        readonly HttpListener listener = new HttpListener();
        readonly string token = LocalGuard.NewToken();
        readonly int port;
        readonly Func<string, Stream> asset;
        readonly string ffmpeg;
        readonly Encoders encoders;
        readonly MediaInfo video;
        readonly object gate = new object();
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
        readonly FontCatalog fonts = new FontCatalog();
        string proxy, output, temp;
        Process export;
        Task<string> exportErrors;

        public string Language = "en";
        public string Theme = "system";
        public string FFprobe;
        public Func<IEnumerable<string>> InstalledFonts = () => new string[0];
        public FontCatalog Fonts { get { return fonts; } }
        public string Url { get; private set; }
        public string LastOutput { get; private set; }

        public StudioServer(string ffmpeg, Encoders encoders, MediaInfo video, Func<string, Stream> asset)
        {
            this.ffmpeg = ffmpeg; this.encoders = encoders; this.video = video; this.asset = asset;
            string dir = Path.GetDirectoryName(ffmpeg);
            FFprobe = Path.Combine(dir ?? "", Path.GetFileName(ffmpeg).Replace("ffmpeg", "ffprobe"));
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            this.port = port;
            listener.Prefixes.Add("http://127.0.0.1:" + port + "/");
            listener.Start();
            Url = "http://127.0.0.1:" + port + "/?t=" + token;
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
                c.Response.Headers["Content-Security-Policy"] = LocalGuard.Csp;
                c.Response.Headers["X-Content-Type-Options"] = "nosniff";
                c.Response.Headers["Referrer-Policy"] = "no-referrer";
                c.Response.Headers["Cache-Control"] = "no-store";
                if (!LocalGuard.HostAllowed(c.Request.Headers["Host"], port) || !LocalGuard.OriginAllowed(c.Request.Headers["Origin"], port))
                    c.Response.StatusCode = 403;
                else if (path == "/" || path == "/studio.js" || path == "/presets.js" || path == "/lang.js" || path == "/studio.css")
                {
                    string name = path == "/" ? "index.html" : path.Substring(1);
                    string type = name.EndsWith(".js") ? "text/javascript" : name.EndsWith(".css") ? "text/css" : "text/html";
                    using (var s = asset(name)) { c.Response.ContentType = type + "; charset=utf-8"; s.CopyTo(c.Response.OutputStream); }
                }
                else if (!LocalGuard.TokenMatches(c.Request.QueryString["t"], token)) c.Response.StatusCode = 403;
                else if (path == "/media") SendFile(c, proxy ?? video.Path);
                else if (path == "/api/state") Reply(c, State());
                else if (path == "/api/proxy/status") Reply(c, ProxyStatus());
                else if (path == "/api/fonts" && c.Request.HttpMethod == "GET") Reply(c, FontList());
                else if (path.StartsWith("/fonts/") && c.Request.HttpMethod == "GET") SendFont(c, path.Substring(7));
                else if (c.Request.HttpMethod != "POST") c.Response.StatusCode = 405;
                else if (path == "/api/proxy") { StartProxy(); Reply(c, ProxyStatus()); }
                else if (path == "/api/log") { string text = Body(c); Log.Warn("Studio page: " + (text.Length > LogLineLimit ? text.Substring(0, LogLineLimit) : text)); Reply(c, new { ok = true }); }
                else if (path == "/api/proxy/cancel") { var job = proxyJob; if (job != null) job.Cancel(); Reply(c, ProxyStatus()); }
                else if (path == "/api/project") { SaveProject(Body(c)); Reply(c, new { ok = true }); }
                else if (path == "/api/fonts/refresh") Reply(c, FontRefresh());
                else if (path == "/api/fonts/get") Reply(c, FontReply(fonts.Download(json.Deserialize<Dictionary<string, string>>(Body(c))["family"])));
                else if (path == "/api/fonts/upload") Reply(c, FontReply(fonts.Save(c.Request.QueryString["name"], ReadAll(c.Request.InputStream))));
                else if (path == "/api/silence") Reply(c, FindCuts(json.Deserialize<CutRequest>(Body(c))));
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
                catch (Exception logged) { Log.Error("Studio#1", logged); }
            }
            finally { try { c.Response.Close(); } catch (Exception logged) { Log.Error("Studio#2", logged); } }
        }

        static byte[] ReadAll(Stream s)
        {
            using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }

        object FontReply(FontFile f)
        {
            return new { family = f.Family, url = "/fonts/" + f.File + "?t=" + token, weight = f.Weight };
        }

        object FontList()
        {
            bool fresh;
            var popular = fonts.Popular(out fresh);
            var installed = new List<string>();
            try { installed = InstalledFonts().Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList(); }
            catch (Exception logged) { Log.Error("Studio#3", logged); }
            return new { installed, popular, fresh, saved = fonts.Cached().Select(FontReply).ToList() };
        }

        object FontRefresh()
        {
            bool live;
            var popular = fonts.Refresh(out live);
            return new { popular, live };
        }

        void SendFont(HttpListenerContext c, string file)
        {
            string path = fonts.PathOf(file);
            if (path == null) { c.Response.StatusCode = 404; return; }
            string ext = Path.GetExtension(path).ToLowerInvariant();
            c.Response.ContentType = ext == ".woff2" ? "font/woff2" : ext == ".woff" ? "font/woff" : ext == ".otf" ? "font/otf" : "font/ttf";
            var bytes = File.ReadAllBytes(path);
            c.Response.ContentLength64 = bytes.Length;
            c.Response.OutputStream.Write(bytes, 0, bytes.Length);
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

        bool backedUp;

        void SaveProject(string body)
        {
            lock (gate)
            {
                if (!backedUp && File.Exists(ProjectPath))
                {
                    try { File.Copy(ProjectPath, ProjectPath + ".bak", true); }
                    catch (Exception logged) { Log.Error("Studio.Backup", logged); }
                }
                backedUp = true;
                File.WriteAllText(ProjectPath, body, Encoding.UTF8);
            }
        }

        string ProjectPath { get { return video.Path + ".clipknife.json"; } }

        object State()
        {
            string srt = Path.ChangeExtension(video.Path, ".srt");
            var codecs = new List<object>();
            foreach (var codec in new[] { Codec.H264, Codec.Hevc, Codec.Av1 })
                if (encoders.Usable(codec))
                {
                    var vendor = encoders.VendorOf(codec);
                    codecs.Add(new { id = codec == Codec.Hevc ? "hevc" : codec == Codec.Av1 ? "av1" : "h264", label = Encoders.CodecName(codec) + (vendor.HasValue ? " · " + Encoders.VendorName(vendor.Value) : "") });
                }
            return new
            {
                codecs,
                language = Language,
                theme = Theme,
                name = Path.GetFileName(video.Path),
                bytes = video.Bytes,
                duration = video.Duration, width = video.Width, height = video.Height, fps = video.Fps,
                srt = File.Exists(srt) ? ReadSubtitles(srt) : null,
                project = File.Exists(ProjectPath) ? File.ReadAllText(ProjectPath, Encoding.UTF8) : null
            };
        }

        static string ReadSubtitles(string file)
        {
            var bytes = File.ReadAllBytes(file);
            try { return new UTF8Encoding(false, true).GetString(bytes); }
            catch (DecoderFallbackException) { return Encoding.GetEncoding(1252).GetString(bytes); }
        }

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

        const int StudioProxyHeight = 720, LogLineLimit = 600, SilenceTimeoutMs = 900000;
        string proxyState = "none", proxyError = "";
        volatile int proxyPercent;
        JobContext proxyJob;

        object ProxyStatus() { var job = proxyJob; return new { state = proxyState, percent = proxyPercent, error = proxyError, left = job == null ? "" : job.TimeLeft ?? "" }; }

        void StartProxy()
        {
            lock (gate)
            {
                if (proxyState == "building" || proxyState == "ready") return;
                proxyState = "building";
                proxyPercent = 0;
                proxyError = "";
                var job = proxyJob = new JobContext { LowPriority = true };
                job.Progress = (pct, label) => proxyPercent = (int)Math.Min(99, pct);
                string file = Path.Combine(Path.GetTempPath(), "clipknife_proxy_" + token + ".mp4");
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    string state = "failed", error = "";
                    try
                    {
                        if (PreviewProxy.Build(ffmpeg, video.Path, file, StudioProxyHeight, video.Duration, job)) state = "ready";
                        else error = "The preview copy could not be created";
                    }
                    catch (OperationCanceledException) { state = "none"; }
                    catch (Exception e) { Log.Error("Studio.Proxy", e); error = e.Message; }
                    lock (gate)
                    {
                        if (state == "ready") { proxy = file; proxyPercent = 100; }
                        proxyState = state;
                        proxyError = error;
                    }
                });
            }
        }

        object FindCuts(CutRequest q)
        {
            if (!(q.start >= 0 && q.end > q.start + 0.05 && q.end <= video.Duration + 0.5 && q.fps >= 1 && q.fps <= 60)) throw new UserError("err_number");
            if (!video.HasAudio) throw new UserError("err_no_audio");
            double length = q.end - q.start;
            var a = new List<string> { "-hide_banner", "-nostdin", "-ss", Fmt.N(q.start), "-t", Fmt.N(length), "-i", video.Path, "-map", "0:a:0", "-af", Silence.DetectFilter, "-f", "null", "-" };
            var r = Proc.Run(ffmpeg, a, SilenceTimeoutMs);
            if (r.Code != 0)
            {
                Log.Warn("Silence detection failed: " + r.Error);
                throw new UserError("err_ffmpeg", r.Error.Trim());
            }
            var found = Silence.Parse(r.Error, length);
            foreach (var f in found) { f[0] += q.start; f[1] += q.start; }
            var keep = Silence.Keep(found, q.end);
            var cuts = Silence.Cuts(keep, q.start, q.end, q.fps);
            if (cuts.Count == 0) throw new UserError("err_all_silent");
            long frames = 0;
            foreach (var c in cuts) frames += c[1];
            return new { cuts, seconds = frames / q.fps };
        }

        string StartExport(ExportRequest q)
        {
            lock (gate)
            {
                Cancel();
                q.Validate(video);
                string dir = Path.GetDirectoryName(video.Path), name = Path.GetFileNameWithoutExtension(video.Path) + "_captioned_" + Resolution.Label(q.ow, q.oh);
                output = Path.Combine(dir, name + ".mp4");
                for (int i = 2; File.Exists(output); i++) output = Path.Combine(dir, name + "_" + i + ".mp4");
                temp = Path.Combine(dir, ".clipknife_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".mp4");
                bool audio = video.HasAudio, cutting = q.Cutting;
                var a = new List<string> { "-hide_banner", "-loglevel", "error", "-nostats", "-y" };
                if (!cutting) a.AddRange(new[] { "-ss", Fmt.N(q.start) });
                a.AddRange(new[] { "-i", video.Path, "-f", "image2pipe", "-framerate", Fmt.N(q.fps), "-c:v", "png", "-i", "pipe:0",
                    "-filter_complex", q.Filter(audio), "-map", "[v]" });
                var filters = q.AudioFilters();
                if (cutting) { if (audio) a.AddRange(new[] { "-map", "[ao]" }); }
                else
                {
                    a.AddRange(new[] { "-map", "0:a:0?" });
                    if (filters.Count > 0) a.AddRange(new[] { "-af", string.Join(",", filters.ToArray()) });
                }
                if (filters.Count > 0) a.AddRange(new[] { "-ar", "48000" });
                var codec = ExportRequest.CodecOf(q.codec);
                if (!encoders.Usable(codec)) throw new UserError("err_encoder");
                a.AddRange(encoders.Quality(codec, q.qp));
                a.AddRange(new[] { "-c:a", "aac", "-b:a", "192k", "-t", Fmt.N(q.Seconds), "-movflags", "+faststart", temp });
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
                return Describe(output);
            }
        }

        object Describe(string file)
        {
            long bytes = new FileInfo(file).Length;
            try
            {
                var r = Proc.Run(FFprobe, new[] { "-v", "error", "-count_packets", "-select_streams", "v:0", "-show_entries",
                    "stream=width,height,nb_read_packets:format=duration", "-of", "default=nw=1", file });
                int w = 0, h = 0; long frames = 0; double seconds = 0;
                foreach (var line in r.Output.Split('\n'))
                {
                    var p = line.Trim().Split('=');
                    if (p.Length != 2) continue;
                    if (p[0] == "width") int.TryParse(p[1], out w);
                    else if (p[0] == "height") int.TryParse(p[1], out h);
                    else if (p[0] == "nb_read_packets") long.TryParse(p[1], out frames);
                    else if (p[0] == "duration") double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds);
                }
                if (w > 0 && h > 0) return new { output = file, bytes, width = w, height = h, label = Resolution.Label(w, h), frames, seconds };
            }
            catch (Exception logged) { Log.Error("Studio#4", logged); }
            return new { output = file, bytes, width = 0, height = 0, label = "", frames = 0L, seconds = 0.0 };
        }

        public bool Exporting { get { return export != null; } }

        public void Cancel()
        {
            lock (gate)
            {
                if (export == null) return;
                try { if (!export.HasExited) { export.Kill(); export.WaitForExit(); } } catch (Exception logged) { Log.Error("Studio#5", logged); }
                export.Dispose(); export = null;
                try { File.Delete(temp); } catch (Exception logged) { Log.Error("Studio#6", logged); }
            }
        }

        public void Dispose()
        {
            Cancel();
            try { listener.Close(); } catch (Exception logged) { Log.Error("Studio#7", logged); }
            if (proxy != null) try { File.Delete(proxy); } catch (Exception logged) { Log.Error("Studio#8", logged); }
        }
    }
}
