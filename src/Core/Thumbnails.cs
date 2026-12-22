using System.IO;

namespace ClipKnife.Core
{
    public static class Thumbnails
    {
        public const int Count = 8;

        public static double[] Times(double duration) { return Times(duration, Count); }

        public static double[] Times(double duration, int count)
        {
            var t = new double[count];
            for (int i = 0; i < count; i++) t[i] = System.Math.Floor(duration * (i + 0.5) / count * 10) / 10;
            return t;
        }

        public static bool Render(string ffmpeg, string source, double at, string png, int width = 192, bool fast = false)
        {
            if (fast && Run(ffmpeg, source, at, png, width, true)) return true;
            return Run(ffmpeg, source, at, png, width, false);
        }

        static bool Run(string ffmpeg, string source, double at, string png, int width, bool keyframesOnly)
        {
            try { if (File.Exists(png)) File.Delete(png); } catch (IOException) { }
            var a = new System.Collections.Generic.List<string> { "-hide_banner", "-nostdin", "-loglevel", "error", "-y" };
            if (keyframesOnly) a.AddRange(new[] { "-skip_frame", "nokey" });
            a.AddRange(new[] { "-ss", Fmt.N(at), "-i", source, "-map", "0:V:0", "-frames:v", "1", "-vf", "scale=" + width + ":-2", "-update", "1", png });
            var r = Proc.Run(ffmpeg, a, 30000);
            return r.Code == 0 && File.Exists(png) && new FileInfo(png).Length > 0;
        }
    }
}
