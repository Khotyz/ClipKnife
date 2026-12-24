using System;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using ClipKnife.Core;

static class CoreTests
{
    static int failed;
    static FFmpegSetup ff;
    static string dir;

    static void Check(string name, bool ok) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) failed++; }

    static MediaInfo Run(string name, Job job, string file)
    {
        job.FFmpeg = ff.FFmpeg;
        job.Enc = new Encoders { SoftwareForTests = true };
        job.Output = Path.Combine(dir, file);
        try
        {
            job.Execute(new JobContext());
            var info = MediaInfo.Probe(ff.FFprobe, job.Output);
            Console.WriteLine("     {0}: {1}x{2} {3:0.00}s {4} bytes audio={5}", file, info.Width, info.Height, info.Duration, info.Bytes, info.HasAudio);
            return info;
        }
        catch (UserError e) { Check(name + " " + e.Message + " " + e.Detail, false); return new MediaInfo(); }
    }

    static int Main()
    {
        ff = FFmpegSetup.Locate(AppDomain.CurrentDomain.BaseDirectory);
        if (!ff.Found) { Console.WriteLine("FFmpeg not found"); return 2; }
        dir = Path.Combine(Path.GetTempPath(), "clipknife tests ção");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);

        string src = Path.Combine(dir, "my source.mp4"), silent = Path.Combine(dir, "silent.mp4");
        Proc.Run(ff.FFmpeg, new[] { "-y", "-f", "lavfi", "-i", "testsrc2=s=1280x720:r=30:d=8", "-f", "lavfi", "-i", "sine=d=8",
            "-c:v", "libx264", "-preset", "ultrafast", "-crf", "12", "-c:a", "aac", "-shortest", src });
        Proc.Run(ff.FFmpeg, new[] { "-y", "-f", "lavfi", "-i", "testsrc=s=480x640:r=25:d=3", "-c:v", "libx264", "-preset", "ultrafast", silent });
        var m = MediaInfo.Probe(ff.FFprobe, src);
        var q = MediaInfo.Probe(ff.FFprobe, silent);
        {
            bool complete = true, placeholders = true;
            var original = Strings.Language;
            foreach (var l in Strings.Languages)
            {
                Strings.Language = "en";
                foreach (var key in Strings.Keys)
                {
                    Strings.Language = "en";
                    string english = Strings.Get(key);
                    Strings.Language = l[0];
                    string other = Strings.Get(key);
                    if (other == key || other.Length == 0) complete = false;
                    for (int n = 0; n < 7; n++)
                        if (english.Contains("{" + n + "}") != other.Contains("{" + n + "}")) placeholders = false;
                }
            }
            Strings.Language = original;
            Check("languages complete", complete);
            Check("language placeholders", placeholders);
            Check("language detect", Strings.Detect("zh-CN") == "zh-CN" && Strings.Detect("pt-PT") == "pt-BR" && Strings.Detect("es-MX") == "es" && Strings.Detect("ko-KR") == "en" && Strings.Valid("xx") == "en");
        }
        Check("probe", m.Width == 1280 && m.Height == 720 && m.HasAudio && !q.HasAudio && Math.Abs(m.Duration - 8) < 0.2);

        {
            string slow = Path.Combine(dir, "slow.png"), quick = Path.Combine(dir, "quick.jpg");
            {
            var light = new MediaInfo { Width = 1280, Height = 720, Fps = 30, Bytes = 50L * 1024 * 1024, BitRate = 4000000 };
            Check("light video is not heavy", !PreviewProxy.IsHeavy(light));
            Check("1440p is heavy", PreviewProxy.IsHeavy(new MediaInfo { Width = 2560, Height = 1440, Fps = 30, Bytes = 1L << 20, BitRate = 1000000 }));
            Check("60 fps is heavy", PreviewProxy.IsHeavy(new MediaInfo { Width = 1920, Height = 1080, Fps = 60, Bytes = 1L << 20, BitRate = 1000000 }));
            Check("big file is heavy", PreviewProxy.IsHeavy(new MediaInfo { Width = 1280, Height = 720, Fps = 30, Bytes = 1200L * 1024 * 1024, BitRate = 1000000 }));
            Check("high bitrate is heavy", PreviewProxy.IsHeavy(new MediaInfo { Width = 1280, Height = 720, Fps = 30, Bytes = 1L << 20, BitRate = 20000000 }));
            Check("audio only is not heavy", !PreviewProxy.IsHeavy(new MediaInfo { Bytes = 900L * 1024 * 1024 }));
            string copy = Path.Combine(dir, "copy.mp4"), big = Path.Combine(dir, "big.mp4");
            var made = Proc.Run(ff.FFmpeg, new[] { "-hide_banner", "-nostdin", "-loglevel", "error", "-y", "-f", "lavfi", "-i", "testsrc2=s=2560x1440:r=60:d=2", "-f", "lavfi", "-i", "sine=d=2", "-c:v", "libx264", "-preset", "ultrafast", "-pix_fmt", "yuv420p", "-c:a", "aac", "-shortest", big }, 60000);
            var seen = new List<double>();
            var ctx = new JobContext { LowPriority = true };
            ctx.Progress = (pct, label) => seen.Add(pct);
            Check("preview copy is built", made.Code == 0 && PreviewProxy.Build(ff.FFmpeg, big, copy, 720, 2, ctx) && File.Exists(copy));
            var probed = MediaInfo.Probe(ff.FFprobe, copy);
            Check("preview copy is light", probed.Height == 720 && probed.Fps <= 30.5 && !PreviewProxy.IsHeavy(probed) && probed.HasAudio);
            Check("preview copy reports progress", seen.Count > 0 && seen[seen.Count - 1] >= 99);
        }
        Check("thumbnail accurate", Thumbnails.Render(ff.FFmpeg, src, 3.3, slow, 320) && new FileInfo(slow).Length > 0);
            Check("thumbnail keyframes only", Thumbnails.Render(ff.FFmpeg, src, 3.3, quick, 320, true) && new FileInfo(quick).Length > 0);
            Check("thumbnail past the end falls back", Thumbnails.Render(ff.FFmpeg, src, 7.9, Path.Combine(dir, "end.jpg"), 160, true));
        }
        var c = Run("compress", new CompressJob { Source = m, MaxBytes = 1048576, Codec = Codec.H264 }, "c.mp4");
        Check("compress under limit", c.Bytes > 0 && c.Bytes <= 1048576);
        var v = Run("vertical", new VerticalJob { Source = m, OffsetX = -20 }, "v.mp4");
        Check("vertical size", v.Width == 1080 && v.Height == 1920 && v.HasAudio);
        Run("vertical black", new VerticalJob { Source = m, BlackBackground = true, Preview10s = true }, "vb.mp4");
        var snap = new VerticalJob { Source = m, FFmpeg = ff.FFmpeg };
        snap.Snapshot(2, Path.Combine(dir, "snap.png"));
        Check("snapshot", File.Exists(Path.Combine(dir, "snap.png")));
        Check("trim fast", Run("trim", new TrimJob { Source = m, Start = 0, End = 3 }, "t.mp4").Duration < 4);
        Check("trim precise", Math.Abs(Run("trimp", new TrimJob { Source = m, Start = 2, End = 5, Precise = true }, "tp.mp4").Duration - 3) < 0.2);
        var cr = Run("crop", new CropJob { Source = m, Box = new CropBox(100, 50, 640, 360), Codec = Codec.H264 }, "cr.mp4");
        Check("crop size", cr.Width == 640 && cr.Height == 360 && cr.HasAudio);
        var odd = new CropBox(101, 51, 301, 201).Aligned();
        Check("crop aligned", odd.X == 100 && odd.Y == 50 && odd.Width == 300 && odd.Height == 200);
        var wide = CropBox.Centered(1280, 720, 1);
        Check("crop ratio", wide.Width == 720 && wide.Height == 720 && wide.X == 280);
        var drag = new CropBox(100, 100, 400, 300).Resized(1, 1, 200, 10, 1, 1280, 720);
        Check("crop resize keeps ratio", drag.Width == drag.Height && drag.X == 100 && drag.Y == 100 && drag.X + drag.Width <= 1280);
        Check("crop move clamps", new CropBox(100, 100, 400, 300).Moved(5000, -5000, 1280, 720).Y == 0);
        Check("crop outside", !new CropBox(1000, 0, 640, 360).Fits(1280, 720));
        Check("gif", Run("gif", new GifJob { Source = m, Length = 2 }, "g.gif").Width == 480);
        foreach (AudioFormat f in Enum.GetValues(typeof(AudioFormat)))
            Check("audio " + f, Run("audio", new AudioJob { Source = m, Format = f, Normalize = f == AudioFormat.Mp3 }, "a." + f.ToString().ToLower()).HasAudio);
        Check("remux", Run("remux", new ConvertJob { Source = m }, "r.mkv").Width == 1280);
        Check("convert", Run("conv", new ConvertJob { Source = m, Remux = false, MaxShortSide = 480, MaxFps = 24 }, "cv.mp4").Height == 480);
        var ad = Run("adjust", new AdjustJob { Source = m, Speed = 2, Rotate = Turn.Right, Normalize = true }, "ad.mp4");
        Check("adjust", ad.Width == 720 && Math.Abs(ad.Duration - 4) < 0.3);
        Check("slow and mute", !Run("slow", new AdjustJob { Source = q, Speed = 0.25, Mute = true }, "sl.mp4").HasAudio);
        string gaps = Path.Combine(dir, "gaps.mp4");
        Proc.Run(ff.FFmpeg, new[] { "-y", "-f", "lavfi", "-i", "testsrc2=s=640x360:r=25:d=10", "-f", "lavfi", "-i", "sine=f=440:d=10",
            "-af", "volume='if(between(t,3,7),0,1)':eval=frame", "-c:v", "libx264", "-preset", "ultrafast", "-c:a", "aac", "-shortest", gaps });
        var gapInfo = MediaInfo.Probe(ff.FFprobe, gaps);
        var cut = Run("silence", new AdjustJob { Source = gapInfo, RemoveSilence = true }, "gaps_cut.mp4");
        Check("remove silence shortens", cut.Duration > 5.5 && cut.Duration < 6.9 && cut.HasAudio && cut.Width == 640);
        var cutFast = Run("silence fast", new AdjustJob { Source = gapInfo, RemoveSilence = true, Speed = 2, Denoise = true, Normalize = true, FadeOut = 0.5 }, "gaps_fast.mp4");
        Check("remove silence with speed and filters", cutFast.Duration > 2.7 && cutFast.Duration < 3.6 && cutFast.HasAudio);
        var cutMute = Run("silence mute", new AdjustJob { Source = gapInfo, RemoveSilence = true, Mute = true }, "gaps_mute.mp4");
        Check("remove silence muted", !cutMute.HasAudio && cutMute.Duration > 5.5 && cutMute.Duration < 6.9);
        try { new AdjustJob { Source = q, RemoveSilence = true, FFmpeg = ff.FFmpeg, Output = Path.Combine(dir, "nosound.mp4") }.Execute(new JobContext()); Check("silence needs audio", false); }
        catch (UserError e) { Check("silence needs audio", e.Message == "err_no_audio"); }
        Check("denoise adjust", Run("denoise", new AdjustJob { Source = m, Denoise = true }, "dn.mp4").HasAudio);
        Check("denoise audio", Run("denoise audio", new AudioJob { Source = m, Denoise = true, Normalize = true, Format = AudioFormat.Flac }, "dn.flac").HasAudio);
        {
            var parsedSilence = Silence.Parse("[silencedetect @ 0x1] silence_start: 3.01\n[silencedetect @ 0x1] silence_end: 7.02 | silence_duration: 4.01\n[silencedetect @ 0x1] silence_start: 9.5\n", 10);
            Check("silence parse", parsedSilence.Count == 2 && Math.Abs(parsedSilence[0][1] - 7.02) < 0.001 && Math.Abs(parsedSilence[1][1] - 10) < 0.001);
            var kept = Silence.Keep(parsedSilence, 10);
            Check("silence keep", kept.Count == 2 && kept[0][1] > 3 && kept[1][0] < 7.02 && kept[1][1] > 9.5);
            var many = new List<double[]>();
            for (int i = 0; i < 400; i++) many.Add(new[] { i * 2.0 + 1, i * 2.0 + 1.0 + 0.4 + (i % 7) * 0.1 });
            Check("silence segments capped", Silence.Keep(many, 800).Count <= Silence.MaxSegments);
            Check("silence graph", Silence.Graph(kept, new[] { "format=yuv420p" }, new string[0], true).Contains("concat=n=2:v=1:a=1"));
        }
        string frame = Path.Combine(dir, "frame.png"), frameJpg = Path.Combine(dir, "frame.jpg"), frameEnd = Path.Combine(dir, "end.png");
        Frames.Save(ff.FFmpeg, src, 2.5, m.Duration, frame);
        Frames.Save(ff.FFmpeg, src, 2.5, m.Duration, frameJpg);
        Frames.Save(ff.FFmpeg, src, m.Duration, m.Duration, frameEnd);
        Check("save frame png", File.Exists(frame) && new FileInfo(frame).Length > 1000);
        Check("save frame jpg and end", File.Exists(frameJpg) && File.Exists(frameEnd));
        {
            string batch = Path.Combine(dir, "batch");
            Directory.CreateDirectory(batch);
            foreach (var n in new[] { "b.MP4", "a.mkv", "notes.txt", "c.mp3" }) File.WriteAllText(Path.Combine(batch, n), "x");
            Directory.CreateDirectory(Path.Combine(batch, "sub"));
            File.WriteAllText(Path.Combine(batch, "sub", "deep.mp4"), "x");
            var folderFiles = Folders.Media(batch).Select(Path.GetFileName).ToArray();
            Check("folder media list", string.Join(",", folderFiles) == "a.mkv,b.MP4,c.mp3");
            Directory.Delete(batch, true);
        }
        var mg = Run("merge", new MergeJob { Sources = new List<MediaInfo> { m, q } }, "mg.mp4");
        Check("merge", mg.Width == 1280 && Math.Abs(mg.Duration - 11) < 0.4 && mg.HasAudio);

        var cancelled = new JobContext(); cancelled.Cancel();
        string keep = Path.Combine(dir, "keep.mp4"); File.WriteAllText(keep, "original");
        try { new TrimJob { Source = m, End = 2, FFmpeg = ff.FFmpeg, Output = keep }.Execute(cancelled); } catch (OperationCanceledException) { }
        Check("cancel keeps existing file", File.ReadAllText(keep) == "original" && Directory.GetDirectories(dir).Length == 0);
        try { new TrimJob { Source = m, End = 2, FFmpeg = ff.FFmpeg, Output = src }.Execute(new JobContext()); Check("same file", false); }
        catch (UserError) { Check("source is protected", true); }
        Check("mkv compress", Run("mkvc", new CompressJob { Source = m, MaxBytes = 1048576, Codec = Codec.Hevc, Container = Container.Mkv }, "c.mkv").Width > 0);
        var faded = Run("fade", new AdjustJob { Source = m, Speed = 2, FadeIn = 1, FadeOut = 1 }, "fd.mp4");
        Check("fade with speed", Math.Abs(faded.Duration - 4) < 0.3 && faded.HasAudio);
        Check("probe details", m.Streams.Count == 2 && m.Streams[0].Codec == "h264" && m.Streams[1].SampleRate > 0 && m.Container.Contains("mp4"));
        var parsed = MediaInfo.Parse("stream|index=0|codec_type=video|width=100|height=50|r_frame_rate=25/1|side_data|rotation=-90\nformat|duration=3.5|format_name=x\n");
        Check("parse rotation", parsed.Width == 50 && parsed.Height == 100 && parsed.Fps == 25 && parsed.Duration == 3.5);

        Func<string, MediaInfo> probe = path => MediaInfo.Probe(ff.FFprobe, path);
        Job[] jobs = {
            new CompressJob { Source = m, MaxBytes = 20971520, Codec = Codec.Av1, AutoScale = false, Container = Container.Mkv },
            new VerticalJob { Source = m, Zoom = 1.35, OffsetX = -7, Blur = 3, BlackBackground = true, Qp = 24 },
            new TrimJob { Source = m, Start = 1.25, End = 4, Precise = true, Codec = Codec.Hevc },
            new CropJob { Source = m, Box = new CropBox(10, 20, 400, 300), Container = Container.Mkv, Qp = 25 },
            new GifJob { Source = m, Start = 1, Length = 2.5, Width = 320, Fps = 24 },
            new AudioJob { Source = m, Format = AudioFormat.Opus, Normalize = true },
            new ConvertJob { Source = m, Remux = false, MaxShortSide = 720, MaxFps = 30 },
            new AdjustJob { Source = m, Speed = 1.5, Rotate = Turn.Left, Mirror = true, FadeIn = 0.5, FadeOut = 2 },
            new MergeJob { Sources = new List<MediaInfo> { m, q }, Container = Container.Mkv, Qp = 29 }
        };
        var history = new History(dir);
        foreach (var job in jobs) { job.Output = Path.Combine(dir, "redo " + job.Tool + job.SuggestedExtension); history.Add(job.ToSpec(), 1, 2, true, null); }
        var saved = new History(dir).Entries;
        bool same = saved.Count == jobs.Length;
        for (int i = 0; same && i < jobs.Length; i++)
        {
            var before = jobs[jobs.Length - 1 - i].ToSpec();
            var after = saved[i].Spec.Build(probe).ToSpec();
            same = before.Tool == after.Tool && before.Output == after.Output && string.Join("|", before.Inputs.ToArray()) == string.Join("|", after.Inputs.ToArray())
                && before.Options.Count == after.Options.Count;
            foreach (var kv in before.Options) same = same && after.Options.ContainsKey(kv.Key) && after.Options[kv.Key] == kv.Value;
            if (!same) Console.WriteLine("     mismatch in " + before.Tool);
        }
        Check("history redo round trip", same);
        var redo = new AudioJob { Source = m, Format = AudioFormat.Flac, Output = Path.Combine(dir, "again.flac") }.ToSpec().Build(probe);
        redo.FFmpeg = ff.FFmpeg;
        redo.Execute(new JobContext());
        Check("redo runs", probe(redo.Output).HasAudio);
        for (int i = 0; i < 60; i++) history.Add(redo.ToSpec(), i, 1, false, "x");
        Check("history limit", new History(dir).Entries.Count == History.Limit && new History(dir).Entries[0].Size == 59);
        history.Clear();
        Check("history clear", new History(dir).Entries.Count == 0);
        File.WriteAllText(Path.Combine(dir, "clipknife.history.json"), "broken{");
        Check("history survives bad file", new History(dir).Entries.Count == 0);

        var presets = new Presets(dir);
        presets.Put("Merge", "My one", new Dictionary<string, string> { { "MgHevc", "1" }, { "MgQMid", "1" }, { "MgMkv", "1" } });
        var applied = new JobSpec { Tool = "Merge" };
        Presets.Apply(applied, new Presets(dir).Get("Merge", "my ONE"));
        Check("preset round trip", applied.Options["codec"] == "hevc" && applied.Options["qp"] == "24" && applied.Options["container"] == "mkv");
        presets.Delete("Merge", "My one");
        Check("preset delete", new Presets(dir).Names("Merge").Count == 0);

        var eta = new EtaEstimator();
        for (int i = 0; i < 12; i++) eta.Add(i, i * 2);
        Check("eta", Math.Abs(eta.Remaining(100) - 39) < 0.01 && eta.Remaining(0) < 0 && eta.Remaining(10000) < 0);
        var jumpy = new EtaEstimator();
        double[] done = { 5, 5.1, 5.2, 45, 45.1, 45.2 };
        for (int i = 0; i < done.Length; i++) jumpy.Add(i, done[i]);
        Check("eta hidden when unstable", jumpy.Remaining(100) < 0);
        Check("eta text", EtaEstimator.Short(72) == "1m 12s" && EtaEstimator.Short(9) == "9s" && EtaEstimator.Short(3720) == "1h 02m");

        var launch = LaunchArgs.Parse(new[] { @"C:\My Videos\a b.mp4", "--tool", "audio" }, new[] { "Compress", "Audio" });
        Check("launch arguments", launch.Tool == "Audio" && launch.Files.Count == 1 && launch.Files[0].EndsWith("a b.mp4"));
        Check("shell command", ShellVerbs.Command(@"C:\Program Files\ClipKnife.exe", "convert") == @"""C:\Program Files\ClipKnife.exe"" ""%1"" --tool convert");

        string manifest = File.ReadAllText(Path.Combine("src", "Shell", "AppxManifest.xml"));
        string native = File.ReadAllText(Path.Combine("src", "Shell", "ClipKnifeShell.cpp"));
        var xml = new System.Xml.XmlDocument();
        xml.LoadXml(manifest);
        bool wired = manifest.Contains("Name=\"" + ShellPackage.Name + "\"") && manifest.Contains("Version=\"" + ShellPackage.Version + "\"");
        wired = wired && manifest.Split(new[] { ShellPackage.Clsid }, StringSplitOptions.None).Length == 2 + ShellVerbs.VideoTypes.Length + ShellVerbs.AudioTypes.Length
            && native.ToUpperInvariant().Contains("0X" + new Guid(ShellPackage.Clsid).ToString("N").Substring(0, 8).ToUpperInvariant());
        foreach (var verb in ShellVerbs.All)
        {
            var g = new Guid(verb.Clsid).ToString("N");
            wired = wired && native.ToUpperInvariant().Contains("0X" + g.Substring(0, 8).ToUpperInvariant())
                && native.Contains("L\"" + verb.Name + "\", L\"" + verb.Tool + "\"");
        }
        Check("Windows 11 menu ids match", wired);
        Check("powershell quoting", ShellPackage.Quoted("C:\\O'Brien\u2019s") == "'C:\\O''Brien\u2019\u2019s'");
        Check("time parsing", Fmt.ParseTime("1:02:03.5") == 3723.5 && Fmt.ParseTime("x") < 0);
        {
            IStringProvider pt = new StringProvider("pt-BR"), en = new StringProvider("en"), bad = new StringProvider("xx");
            Check("string providers are independent", pt.Get("cancel") == "Cancelar" && en.Get("cancel") == "Cancel" && bad.Language == "en" && pt.Has("cancel") && !pt.Has("nope"));
            var before = Strings.Current;
            Strings.Current = pt;
            Check("injected provider is used", Strings.Get("cancel") == "Cancelar" && Strings.Language == "pt-BR");
            Strings.Current = before;
        }
        Check("quoting", Proc.Quote(@"C:\a b\") == "\"C:\\a b\\\\\"");

        var pin = FFmpegSetup.Pinned;
        Check("ffmpeg pin", System.Text.RegularExpressions.Regex.IsMatch(pin.Sha256, "^[0-9a-f]{64}$") && pin.Urls.Length >= 2 && pin.File.Contains(pin.Version));
        bool sameFile = true, secure = true;
        foreach (var u in pin.Urls) { sameFile &= u.EndsWith("/" + pin.File); secure &= u.StartsWith("https://"); }
        Check("ffmpeg mirrors share the pinned file", sameFile && secure);
        string pinFile = Path.Combine(dir, "pin.bin");
        File.WriteAllText(pinFile, "abc");
        Check("ffmpeg verify", FFmpegSetup.Verify(pinFile, "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD") && !FFmpegSetup.Verify(pinFile, pin.Sha256));

        Check("token compare", LocalGuard.TokenMatches("abc", "abc") && !LocalGuard.TokenMatches("abd", "abc") && !LocalGuard.TokenMatches("ab", "abc") && !LocalGuard.TokenMatches("abcd", "abc") && !LocalGuard.TokenMatches(null, "abc"));
        Check("host guard", LocalGuard.HostAllowed("127.0.0.1:5000", 5000) && !LocalGuard.HostAllowed("localhost:5000", 5000) && !LocalGuard.HostAllowed("evil.com:5000", 5000) && !LocalGuard.HostAllowed(null, 5000));
        Check("origin guard", LocalGuard.OriginAllowed(null, 5000) && LocalGuard.OriginAllowed("http://127.0.0.1:5000", 5000) && !LocalGuard.OriginAllowed("http://evil.com", 5000) && !LocalGuard.OriginAllowed("null", 5000));
        Check("token length", LocalGuard.NewToken().Length == 48 && LocalGuard.NewToken() != LocalGuard.NewToken());

        string rel = "{\"tag_name\":\"v1.2.0\",\"html_url\":\"https://x\",\"assets\":[{\"name\":\"ClipKnife-Portable.exe\",\"browser_download_url\":\"https://x/e\",\"digest\":\"sha256:" + new string('a', 64) + "\"}]}";
        Check("update needs digest", Updater.Parse(rel.Replace("sha256:", "md5:"), "1.1.9") == null);
        Check("tag formats", Updater.ParseVersion("v.1.0.0") != null && Updater.ParseVersion("v1.0.0") != null && Updater.ParseVersion("1.0") != null && Updater.ParseVersion(".1.0") == null);
        Check("update newer", Updater.Parse(rel, "1.1.9") != null);
        Check("update same or older", Updater.Parse(rel, "1.2.0") == null && Updater.Parse(rel, "2.0.0") == null);
        string exe = Path.Combine(dir, "app.exe"), fresh = exe + ".new";
        File.WriteAllText(exe, "old"); File.WriteAllText(fresh, "new");
        Updater.Swap(exe, fresh, exe + ".old");
        Check("update swap", File.ReadAllText(exe) == "new" && File.ReadAllText(exe + ".old") == "old");
        File.WriteAllText(Updater.PendingFile(exe), "0");
        Check("first boot is allowed", !Updater.NeedsRollback(exe) && File.ReadAllText(Updater.PendingFile(exe)) == "1");
        Check("second boot rolls back", Updater.NeedsRollback(exe) && Updater.Rollback(exe) && File.ReadAllText(exe) == "old" && !File.Exists(Updater.PendingFile(exe)));
        File.WriteAllText(exe + ".old", "old2"); File.WriteAllText(Updater.PendingFile(exe), "1");
        Updater.Confirm(exe);
        Check("confirm cleans up", !File.Exists(exe + ".old") && !File.Exists(Updater.PendingFile(exe)) && !File.Exists(exe + ".bad"));
        Check("no backup no rollback", !Updater.Rollback(exe));

        {
            var table = new Dictionary<Codec, Dictionary<Vendor, string>> { { Codec.H264, new Dictionary<Vendor, string> { { Vendor.Nvidia, "h264_nvenc" }, { Vendor.Software, "libx264" } } }, { Codec.Av1, new Dictionary<Vendor, string> { { Vendor.Amd, "av1_amf" } } } };
            Dictionary<Codec, Dictionary<Vendor, string>> back;
            Check("encoder cache roundtrip", EncoderCache.TryParse(EncoderCache.Serialize(table), out back) && back[Codec.H264][Vendor.Nvidia] == "h264_nvenc" && back[Codec.Av1][Vendor.Amd] == "av1_amf" && back.Count == 2);
            Check("encoder cache rejects junk", !EncoderCache.TryParse("nonsense", out back) && !EncoderCache.TryParse("", out back) && !EncoderCache.TryParse("H264:Gpu=x;", out back));
            Check("encoder cache key", EncoderCache.Key("a", "amd") != EncoderCache.Key("a", "nvidia") && EncoderCache.Key("a", "amd") != EncoderCache.Key("b", "amd"));
            var now = new DateTime(2026, 5, 10, 0, 0, 0, DateTimeKind.Utc);
            Check("encoder cache age", EncoderCache.Fresh(now.AddDays(-1).Ticks.ToString(), now) && !EncoderCache.Fresh(now.AddDays(-8).Ticks.ToString(), now) && !EncoderCache.Fresh("x", now));
        }
        {
            var old = Settings.FromLines(new[] { "auto_update=true", "shell_menu=1", "driver_prompt=No", "language=de", "enc_cache=x", "custom=7" });
            Check("settings migrate flags", old.AutoUpdate && old.ShellMenu && !old.DriverPrompt && old.Language == "de" && old.Get("custom", "") == "7");
            Check("settings migrate drops cache", old.EncoderCacheData == "" && old.Get("settings_version", "") == Settings.SchemaVersion.ToString());
            var blank = Settings.FromLines(new string[0]);
            Check("settings defaults", blank.AutoUpdate && blank.DriverPrompt && !blank.ShellMenu && blank.Tool == "Compress" && blank.Encoder == "auto" && blank.Language == null && !blank.ShellMenuAnswered && blank.ShellVerb("trim"));
            blank.ShellMenu = true; blank.SetShellVerb("trim", false);
            Check("settings typed roundtrip", blank.ShellMenu && blank.ShellMenuAnswered && !blank.ShellVerb("trim") && blank.ShellVerb("gif"));
        }
        var listed = Encoders.ParseList(" V....D h264_nvenc           NVIDIA NVENC H.264 encoder\n V....D hevc_amf              AMD AMF HEVC encoder\n A....D aac                   AAC\n V..... libx264               x264\n");
        Check("encoder list", listed.Contains("h264_nvenc") && listed.Contains("hevc_amf") && listed.Contains("libx264") && !listed.Contains("aac"));
        Check("encoder preference", Encoders.ValidPreference("NVIDIA") && Encoders.ValidPreference("auto") && !Encoders.ValidPreference("intel") && !Encoders.ValidPreference(null));
        var enc = new Encoders();
        var matrix = new Dictionary<Codec, Dictionary<Vendor, string>>();
        matrix[Codec.H264] = new Dictionary<Vendor, string> { { Vendor.Amd, "h264_amf" }, { Vendor.Nvidia, "h264_nvenc" }, { Vendor.Software, "libx264" } };
        matrix[Codec.Hevc] = new Dictionary<Vendor, string> { { Vendor.Amd, "hevc_amf" }, { Vendor.Software, "libx265" } };
        matrix[Codec.Av1] = new Dictionary<Vendor, string> { { Vendor.Software, "libsvtav1" } };
        enc.Fill(matrix);
        enc.Select("auto");
        Check("auto picks nvidia first", enc.Name(Codec.H264) == "h264_nvenc" && enc.Name(Codec.Hevc) == "hevc_amf" && enc.Name(Codec.Av1) == "libsvtav1");
        enc.Select("amd");
        Check("amd preference", enc.Name(Codec.H264) == "h264_amf" && enc.VendorOf(Codec.Av1) == Vendor.Software);
        enc.Select("software");
        Check("software preference", enc.Name(Codec.H264) == "libx264" && enc.Name(Codec.Hevc) == "libx265");
        enc.Select("nvidia");
        Check("missing hardware codec falls back", enc.Name(Codec.Hevc) == "hevc_amf" && enc.Summary().Contains("NVIDIA: H.264"));
        enc.Fill(new Dictionary<Codec, Dictionary<Vendor, string>>());
        enc.Select("auto");
        Check("nothing usable", !enc.Usable(Codec.H264) && !enc.Usable(Codec.Av1));
        enc.Fill(matrix); enc.Select("nvidia");
        Check("nvenc arguments", string.Join(" ", enc.Bitrate(Codec.H264, 2000).ToArray()).Contains("h264_nvenc") && string.Join(" ", enc.Quality(Codec.H264, 20).ToArray()).Contains("-rc constqp"));
        enc.Select("software");
        Check("software arguments", string.Join(" ", enc.Quality(Codec.H264, 20).ToArray()).Contains("-crf 20") && string.Join(" ", enc.Quality(Codec.Av1, 20).ToArray()).Contains("libsvtav1"));

        var plan = CompressJob.MakePlan(new MediaInfo { Duration = 60, Width = 1920, Height = 1080, Fps = 30, HasAudio = true }, 20 * 1048576.0, Codec.Hevc, true);
        Check("compress budget", plan.VideoKbps > 2500 && plan.VideoKbps < 2650);
        Check("compress targets 97 percent", Math.Abs(CompressJob.TargetFill - 0.97) < 1e-9 && Math.Abs(plan.VideoKbps * 1000 * 60 + 128 * 1000 * 60 - 20 * 1048576.0 * 8 * 0.97) < 1000);
        Check("compress keeps a landing at 95 percent", CompressJob.NextBitrate(1000, 95, 100, false, 1) == 0);
        Check("compress retries below 93 percent", CompressJob.NextBitrate(1000, 90, 100, false, 1) > 1000 && CompressJob.NextBitrate(1000, 92.9, 100, false, 1) > 1000);
        Check("compress retries only once", CompressJob.NextBitrate(1000, 90, 100, true, 2) == 0 && CompressJob.NextBitrate(1000, 90, 100, false, 4) == 0);
        Check("compress shrinks when over the limit", CompressJob.NextBitrate(1000, 120, 100, true, 2) < 1000 && CompressJob.NextBitrate(1000, 100.5, 100, false, 1) < 1000);

        Check("popular fonts parse", FontCatalog.ParsePopular(")]}'\n{\"familyMetadataList\":[{\"family\":\"Zed\",\"popularity\":3,\"category\":\"Sans Serif\"},{\"family\":\"Mono One\",\"popularity\":1,\"category\":\"Monospace\"},{\"family\":\"Alpha Beta\",\"popularity\":2,\"category\":\"Display\"}]}").SequenceEqual(new[] { "Alpha Beta", "Zed" }));
        Check("font weight", FontCatalog.PickWeight(new[] { 400, 500, 800, 900 }) == 800 && FontCatalog.PickWeight(new[] { 400, 300 }) == 400 && FontCatalog.PickWeight(new int[0]) == 0);
        int fw; string fu;
        string variants = "{\"variants\":{\"400\":{\"normal\":{\"latin\":{\"url\":{\"woff2\":\"https://cdn.example/a-400.woff2\"}}},\"italic\":{}},\"700\":{\"normal\":{\"latin\":{\"url\":{\"woff2\":\"https://cdn.example/a-700.woff2\"}},\"cyrillic\":{}}}}}";
        Check("font variant", FontCatalog.ReadVariant(variants, out fw, out fu) && fw == 700 && fu == "https://cdn.example/a-700.woff2");
        Check("font id", FontCatalog.Id("  Bebas   Neue ") == "bebas-neue" && FontCatalog.Title("bebas-neue") == "Bebas Neue" && !FontCatalog.ValidFamily("../x") && FontCatalog.ValidFamily("Open Sans"));
        var requested = new List<string>();
        var fonts = new FontCatalog { Directory = Path.Combine(dir, "fonts") };
        fonts.Http = url => { requested.Add(url); return url.StartsWith(FontCatalog.ApiUrl) ? Encoding.UTF8.GetBytes(variants) : new byte[400]; };
        var got = fonts.Download("Bebas Neue");
        Check("font download", got.Weight == 700 && got.File == "g-bebas-neue-700.woff2" && File.Exists(Path.Combine(fonts.Directory, got.File)) && requested.Count == 2 && requested[0] == FontCatalog.ApiUrl + "bebas-neue");
        fonts.Download("Bebas Neue");
        Check("font cached", requested.Count == 2 && fonts.Cached().Count == 1 && fonts.Cached()[0].Family == "Bebas Neue");
        var uploaded = fonts.Save("My-Font_Bold.ttf", new byte[500]);
        Check("font upload", uploaded.File == "u-my-font-bold.ttf" && fonts.PathOf(uploaded.File) != null && fonts.PathOf("../x.ttf") == null && fonts.Cached().Count == 2);
        bool refused = false;
        try { fonts.Save("evil.exe", new byte[500]); } catch (UserError) { refused = true; }
        Check("font upload type", refused);
        fonts.Http = url => { throw new IOException("offline"); };
        bool live;
        var fallback = fonts.Refresh(out live);
        Check("popular fallback", !live && fallback.Count == FontCatalog.Builtin.Length && fallback[0] == "Montserrat");
        Check("resolution label", Resolution.Label(1080, 1920) == "1080p" && Resolution.Label(3840, 2160) == "4K" && Resolution.Label(1280, 720) == "720p");

        string changelog = File.ReadAllText("CHANGELOG.md");
        Check("changelog has notes", changelog.TrimStart().StartsWith("## What's new") && changelog.Split('\n').Length > 3);

        Console.WriteLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        return failed;
    }
}
