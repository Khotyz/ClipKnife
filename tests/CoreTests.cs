using System;
using System.Collections.Generic;
using System.IO;
using ClipKnife.Core;

/// <summary>
/// Runs every tool against a real FFmpeg using software encoders.
/// AMD hardware encoding cannot be covered here and must be tested on an AMD machine.
/// </summary>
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
        Check("probe", m.Width == 1280 && m.Height == 720 && m.HasAudio && !q.HasAudio && Math.Abs(m.Duration - 8) < 0.2);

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
        Check("gif", Run("gif", new GifJob { Source = m, Length = 2 }, "g.gif").Width == 480);
        foreach (AudioFormat f in Enum.GetValues(typeof(AudioFormat)))
            Check("audio " + f, Run("audio", new AudioJob { Source = m, Format = f, Normalize = f == AudioFormat.Mp3 }, "a." + f.ToString().ToLower()).HasAudio);
        Check("remux", Run("remux", new ConvertJob { Source = m }, "r.mkv").Width == 1280);
        Check("convert", Run("conv", new ConvertJob { Source = m, Remux = false, MaxShortSide = 480, MaxFps = 24 }, "cv.mp4").Height == 480);
        var ad = Run("adjust", new AdjustJob { Source = m, Speed = 2, Rotate = Turn.Right, Normalize = true }, "ad.mp4");
        Check("adjust", ad.Width == 720 && Math.Abs(ad.Duration - 4) < 0.3);
        Check("slow and mute", !Run("slow", new AdjustJob { Source = q, Speed = 0.25, Mute = true }, "sl.mp4").HasAudio);
        var mg = Run("merge", new MergeJob { Sources = new List<MediaInfo> { m, q } }, "mg.mp4");
        Check("merge", mg.Width == 1280 && Math.Abs(mg.Duration - 11) < 0.4 && mg.HasAudio);

        var cancelled = new JobContext(); cancelled.Cancel();
        string keep = Path.Combine(dir, "keep.mp4"); File.WriteAllText(keep, "original");
        try { new TrimJob { Source = m, End = 2, FFmpeg = ff.FFmpeg, Output = keep }.Execute(cancelled); } catch (OperationCanceledException) { }
        Check("cancel keeps existing file", File.ReadAllText(keep) == "original" && Directory.GetDirectories(dir).Length == 0);
        try { new TrimJob { Source = m, End = 2, FFmpeg = ff.FFmpeg, Output = src }.Execute(new JobContext()); Check("same file", false); }
        catch (UserError) { Check("source is protected", true); }
        Check("time parsing", Fmt.ParseTime("1:02:03.5") == 3723.5 && Fmt.ParseTime("x") < 0);
        Check("quoting", Proc.Quote(@"C:\a b\") == "\"C:\\a b\\\\\"");

        string pkg, sha;
        Check("package choice", FFmpegSetup.PickPackage("aa  ffmpeg-master-latest-win64-lgpl.zip\nbb  ffmpeg-n8.1-latest-win64-lgpl-8.1.zip\ncc  ffmpeg-n9.1-latest-win64-lgpl-9.1.zip\ndd  ffmpeg-n9.1-latest-win64-gpl-9.1.zip\n", out pkg, out sha) && sha == "cc");

        string rel = "{\"tag_name\":\"v1.2.0\",\"html_url\":\"https://x\",\"assets\":[{\"name\":\"ClipKnife-Portable.exe\",\"browser_download_url\":\"https://x/e\",\"digest\":\"sha256:" + new string('a', 64) + "\"}]}";
        Check("update needs digest", Updater.Parse(rel.Replace("sha256:", "md5:"), "1.1.9") == null);
        Check("tag formats", Updater.ParseVersion("v.1.0.0") != null && Updater.ParseVersion("v1.0.0") != null && Updater.ParseVersion("1.0") != null && Updater.ParseVersion(".1.0") == null);
        Check("update newer", Updater.Parse(rel, "1.1.9") != null);
        Check("update same or older", Updater.Parse(rel, "1.2.0") == null && Updater.Parse(rel, "2.0.0") == null);
        string exe = Path.Combine(dir, "app.exe"), fresh = exe + ".new";
        File.WriteAllText(exe, "old"); File.WriteAllText(fresh, "new");
        Updater.Swap(exe, fresh, exe + ".old");
        Check("update swap", File.ReadAllText(exe) == "new" && File.ReadAllText(exe + ".old") == "old");

        Console.WriteLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
        return failed;
    }
}
