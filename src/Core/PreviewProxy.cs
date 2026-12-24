using System;
using System.Collections.Generic;
using System.IO;

namespace ClipKnife.Core
{
    public static class PreviewProxy
    {
        public const long MaxDirectBytes = 300L * 1024 * 1024;
        public const long MaxDirectBitRate = 16000000;
        public const int MaxDirectWidth = 1920, MaxDirectHeight = 1088;
        public const double MaxDirectFps = 31;
        public const int KeyframeInterval = 12;

        public static bool IsHeavy(MediaInfo info)
        {
            return info.HasVideo && (info.Bytes > MaxDirectBytes || info.Width > MaxDirectWidth || info.Height > MaxDirectHeight || info.Fps > MaxDirectFps || info.BitRate > MaxDirectBitRate);
        }

        public static List<string> Arguments(string input, string output, int height, bool hardware)
        {
            var a = new List<string> { "-hide_banner", "-nostdin", "-loglevel", "error", "-y" };
            if (hardware) a.AddRange(new[] { "-hwaccel", "auto" });
            a.AddRange(new[] { "-i", input, "-map", "0:V:0", "-map", "0:a:0?",
                "-vf", "fps=fps='min(30,source_fps)',scale=w='if(gt(iw,ih),-2,min(" + height + ",iw))':h='if(gt(iw,ih),min(" + height + ",ih),-2)':flags=fast_bilinear,format=yuv420p",
                "-c:v", "libx264", "-preset", "ultrafast", "-crf", "26", "-g", KeyframeInterval.ToString(),
                "-c:a", "aac", "-b:a", "128k", "-movflags", "+faststart", output });
            return a;
        }

        public static bool Build(string ffmpeg, string input, string output, int height, double duration, JobContext ctx)
        {
            foreach (bool hardware in new[] { true, false })
            {
                ctx.ThrowIfCancelled();
                try
                {
                    var r = Proc.Encode(ffmpeg, Arguments(input, output, height, hardware), duration, "", ctx);
                    if (r.Code == 0 && File.Exists(output) && new FileInfo(output).Length > 0) return true;
                    Log.Warn("Preview copy failed (hardware=" + hardware + "): " + r.Error);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e) { Log.Error("PreviewProxy.Build", e); }
                try { if (File.Exists(output)) File.Delete(output); } catch (Exception logged) { Log.Error("PreviewProxy#1", logged); }
            }
            return false;
        }
    }
}
