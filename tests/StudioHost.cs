using System;
using System.IO;
using System.Threading;
using ClipKnife.Core;

/// <summary>Serves the caption studio with a software encoder, for the browser test (tests/studio_test.py).</summary>
static class StudioHost
{
    static void Main(string[] args)
    {
        var ff = FFmpegSetup.Locate(AppDomain.CurrentDomain.BaseDirectory);
        var video = MediaInfo.Probe(ff.FFprobe, Path.GetFullPath(args[0]));
        using (var s = new StudioServer(ff.FFmpeg, new Encoders { SoftwareForTests = true }, video,
            name => File.OpenRead(Path.Combine(args[1], name))))
        {
            Console.WriteLine(s.Url);
            Console.Out.Flush();
            Thread.Sleep(Timeout.Infinite);
        }
    }
}
