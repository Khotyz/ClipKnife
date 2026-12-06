using System;
using System.Collections.Generic;

namespace ClipKnife.Core
{
    public struct CropBox
    {
        public const int Smallest = 128;
        public int X, Y, Width, Height;

        public CropBox(int x, int y, int width, int height) { X = x; Y = y; Width = width; Height = height; }

        static int Even(double v) { return (int)Math.Floor(v / 2 + 0.0001) * 2; }
        static double Between(double v, double low, double high) { return Math.Max(low, Math.Min(high, v)); }

        public static int MinSide(int source) { return Math.Min(Smallest, Even(source)); }

        public bool Fits(int sourceWidth, int sourceHeight)
        {
            return X >= 0 && Y >= 0 && Width >= MinSide(sourceWidth) && Height >= MinSide(sourceHeight) &&
                (long)X + Width <= sourceWidth && (long)Y + Height <= sourceHeight;
        }

        public CropBox Aligned() { return new CropBox(Even(X), Even(Y), Even(Width), Even(Height)); }

        public static double Ratio(string text)
        {
            var parts = (text ?? "").Split(':');
            if (parts.Length != 2) return 0;
            double w = MediaInfo.Num(parts[0], 0), h = MediaInfo.Num(parts[1], 0);
            double r = w > 0 && h > 0 ? w / h : 0;
            return r >= 0.05 && r <= 20 ? r : 0;
        }

        public static CropBox Centered(int sourceWidth, int sourceHeight, double ratio)
        {
            double w = Even(sourceWidth), h = Even(sourceHeight);
            if (ratio > 0)
            {
                if (w / ratio <= h) h = w / ratio;
                else w = h * ratio;
            }
            return Snap((sourceWidth - w) / 2, (sourceHeight - h) / 2, w, h, sourceWidth, sourceHeight);
        }

        static CropBox Snap(double x, double y, double width, double height, int sourceWidth, int sourceHeight)
        {
            int maxW = Even(sourceWidth), maxH = Even(sourceHeight);
            int w = (int)Between(Even(width + 0.5), MinSide(sourceWidth), maxW);
            int h = (int)Between(Even(height + 0.5), MinSide(sourceHeight), maxH);
            return new CropBox((int)Between(Even(x + 0.5), 0, maxW - w), (int)Between(Even(y + 0.5), 0, maxH - h), w, h);
        }

        public CropBox Moved(double dx, double dy, int sourceWidth, int sourceHeight)
        {
            return Snap(X + dx, Y + dy, Width, Height, sourceWidth, sourceHeight);
        }

        public CropBox Resized(int edgeX, int edgeY, double dx, double dy, double ratio, int sourceWidth, int sourceHeight)
        {
            double maxW = Even(sourceWidth), maxH = Even(sourceHeight);
            double minW = MinSide(sourceWidth), minH = MinSide(sourceHeight);
            double left = X, right = X + Width, top = Y, bottom = Y + Height;
            if (edgeX < 0) left = Between(left + dx, 0, Math.Max(0, right - minW));
            if (edgeX > 0) right = Between(right + dx, Math.Min(maxW, left + minW), maxW);
            if (edgeY < 0) top = Between(top + dy, 0, Math.Max(0, bottom - minH));
            if (edgeY > 0) bottom = Between(bottom + dy, Math.Min(maxH, top + minH), maxH);
            double w = right - left, h = bottom - top;
            if (ratio <= 0 || (edgeX == 0 && edgeY == 0)) return Snap(left, top, w, h, sourceWidth, sourceHeight);

            if (edgeY == 0) h = w / ratio;
            else if (edgeX == 0) w = h * ratio;
            else if (w / ratio > h) h = w / ratio;
            else w = h * ratio;

            double centerX = X + Width / 2.0, centerY = Y + Height / 2.0;
            double roomW = edgeX < 0 ? X + Width : edgeX > 0 ? maxW - X : 2 * Math.Min(centerX, maxW - centerX);
            double roomH = edgeY < 0 ? Y + Height : edgeY > 0 ? maxH - Y : 2 * Math.Min(centerY, maxH - centerY);
            double grow = Math.Max(1, Math.Max(minW / Math.Max(1, w), minH / Math.Max(1, h)));
            w *= grow;
            h *= grow;
            double shrink = Math.Min(1, Math.Min(roomW / w, roomH / h));
            w *= shrink;
            h *= shrink;
            double x = edgeX < 0 ? X + Width - w : edgeX > 0 ? X : centerX - w / 2;
            double y = edgeY < 0 ? Y + Height - h : edgeY > 0 ? Y : centerY - h / 2;
            return Snap(x, y, w, h, sourceWidth, sourceHeight);
        }
    }

    public class CropJob : Job
    {
        public MediaInfo Source;
        public CropBox Box;
        public Codec Codec = Codec.H264;
        public int Qp = 20;
        public Container Container = Container.Mp4;

        public override string Tool { get { return "Crop"; } }
        public override string Suffix { get { return "_cropped"; } }
        public override string ForcedExtension { get { return Container == Container.Mkv ? ".mkv" : ".mp4"; } }
        public override Codec? EncodingCodec { get { return Codec; } }

        protected override void Write(JobSpec s)
        {
            s.Set("x", Box.X);
            s.Set("y", Box.Y);
            s.Set("width", Box.Width);
            s.Set("height", Box.Height);
            s.Set("codec", Codec);
            s.Set("qp", Qp);
            s.Set("container", Container);
        }

        public override void Read(JobSpec s, Func<string, MediaInfo> probe)
        {
            Source = Source1(s, probe, true);
            var full = CropBox.Centered(Source.Width, Source.Height, 0);
            if (s.Has("aspect"))
            {
                double ratio = CropBox.Ratio(s.Text("aspect", ""));
                if (ratio <= 0) throw new UserError("err_option", "aspect");
                full = CropBox.Centered(Source.Width, Source.Height, ratio);
            }
            int w = s.Whole("width", full.Width, 1, 100000);
            int h = s.Whole("height", full.Height, 1, 100000);
            int x = s.Whole("x", Math.Max(0, (Source.Width - w) / 2), 0, 100000);
            int y = s.Whole("y", Math.Max(0, (Source.Height - h) / 2), 0, 100000);
            Box = new CropBox(x, y, w, h);
            Codec = s.Pick("codec", Codec.H264);
            Qp = s.Whole("qp", 20, 0, 51);
            Container = s.Pick("container", Container.Mp4);
            Validate();
        }

        public void Validate()
        {
            if (!Box.Fits(Source.Width, Source.Height) || !Box.Aligned().Fits(Source.Width, Source.Height))
                throw new UserError("err_crop", Source.Width + "×" + Source.Height);
        }

        protected override IEnumerable<string> Inputs() { return new[] { Source.Path }; }

        protected override string Render(string work, JobContext ctx, JobResult result)
        {
            Validate();
            var box = Box.Aligned();
            var a = new List<string> { "-i", Source.Path, "-map", "0:V:0", "-map", "0:a?",
                "-vf", "crop=" + box.Width + ":" + box.Height + ":" + box.X + ":" + box.Y + ",format=yuv420p" };
            a.AddRange(Enc.Quality(Codec, Qp));
            a.AddRange(Aac);
            AddFastStart(a);
            return Single(work, ctx, a, Source.Duration);
        }
    }
}
