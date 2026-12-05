using System.IO;

namespace ClipKnife.Core
{
    public static class Thumbnails
    {
        public const int Count = 8;

        public static double[] Times(double duration)
        {
            var t = new double[Count];
            for (int i = 0; i < Count; i++) t[i] = System.Math.Floor(duration * (i + 0.5) / Count * 10) / 10;
            return t;
        }

        public static bool Render(string ffmpeg, string source, double at, string png)
        {
            var r = Proc.Run(ffmpeg, new[] { "-hide_banner", "-nostdin", "-loglevel", "error", "-y", "-ss", Fmt.N(at), "-i", source,
                "-map", "0:V:0", "-frames:v", "1", "-vf", "scale=192:108:force_original_aspect_ratio=decrease", "-update", "1", png }, 30000);
            return r.Code == 0 && File.Exists(png);
        }
    }
}
