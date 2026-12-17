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

        public static bool Render(string ffmpeg, string source, double at, string png, int width = 192)
        {
            var r = Proc.Run(ffmpeg, new[] { "-hide_banner", "-nostdin", "-loglevel", "error", "-y", "-ss", Fmt.N(at), "-i", source,
                "-map", "0:V:0", "-frames:v", "1", "-vf", "scale=" + width + ":-2", "-update", "1", png }, 30000);
            return r.Code == 0 && File.Exists(png);
        }
    }
}
