using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using ClipKnife.Core;

namespace ClipKnife.App
{
    public partial class MainView
    {
        static readonly string[] CropAspects = { "CrAFree", "CrAOrig", "CrA169", "CrA916", "CrA11", "CrA43", "CrA45" };

        CropBox cropShown, cropStart;
        Point cropFrom;
        int cropEdgeX, cropEdgeY;
        bool cropMoving, cropDragging, cropWriting;
        double cropScale;
        string cropFrame;
        int cropGeneration;
        DispatcherTimer cropDelay;
        System.Windows.Shapes.Path cropShade;
        Rectangle cropBorder;
        readonly Rectangle[] cropHandles = new Rectangle[8];
        static readonly int[,] CropGrips = { { -1, -1 }, { 0, -1 }, { 1, -1 }, { 1, 0 }, { 1, 1 }, { 0, 1 }, { -1, 1 }, { -1, 0 } };

        void WireCrop()
        {
            var canvas = E<Canvas>("CrCanvas");
            cropShade = new System.Windows.Shapes.Path { Fill = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), IsHitTestVisible = false };
            cropBorder = new Rectangle { StrokeThickness = 2, IsHitTestVisible = false };
            cropBorder.SetResourceReference(Shape.StrokeProperty, "Accent");
            canvas.Children.Add(cropShade);
            canvas.Children.Add(cropBorder);
            for (int i = 0; i < cropHandles.Length; i++)
            {
                cropHandles[i] = new Rectangle { Width = 10, Height = 10, Fill = Brushes.White, StrokeThickness = 1, IsHitTestVisible = false };
                cropHandles[i].SetResourceReference(Shape.StrokeProperty, "Accent");
                canvas.Children.Add(cropHandles[i]);
            }

            E<Border>("CrStage").SizeChanged += (s, e) => DrawCrop();
            canvas.MouseLeftButtonDown += CropPress;
            canvas.MouseMove += CropDrag;
            canvas.MouseLeftButtonUp += (s, e) => { if (cropDragging) { cropDragging = false; canvas.ReleaseMouseCapture(); } };
            canvas.LostMouseCapture += (s, e) => cropDragging = false;

            foreach (var name in CropAspects) E<RadioButton>(name).Checked += (s, e) => FitCrop();
            Click("CrReset", () =>
            {
                E<RadioButton>("CrAFree").IsChecked = true;
                if (HasCropSource) SetCrop(CropBox.Centered(source.Width, source.Height, 0));
            });
            foreach (var name in new[] { "CrX", "CrY", "CrW", "CrH" })
            {
                var box = E<TextBox>(name);
                box.TextChanged += (s, e) =>
                {
                    if (cropWriting) return;
                    if (box.IsKeyboardFocused) E<RadioButton>("CrAFree").IsChecked = true;
                    CropTyped();
                };
            }

            cropDelay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(CropDebounceMs) };
            cropDelay.Tick += (s, e) => { cropDelay.Stop(); LoadCropFrame(); };
            E<Slider>("CrPos").ValueChanged += (s, e) => { cropDelay.Stop(); cropDelay.Start(); };
        }

        bool HasCropSource { get { return source != null && source.HasVideo; } }

        double CropRatio()
        {
            if (On("CrAOrig")) return HasCropSource ? (double)source.Width / source.Height : 0;
            if (On("CrA169")) return 16.0 / 9;
            if (On("CrA916")) return 9.0 / 16;
            if (On("CrA11")) return 1;
            if (On("CrA43")) return 4.0 / 3;
            if (On("CrA45")) return 4.0 / 5;
            return 0;
        }

        void FitCrop()
        {
            if (!HasCropSource || On("CrAFree")) return;
            SetCrop(CropBox.Centered(source.Width, source.Height, CropRatio()));
        }

        void ResetCrop()
        {
            cropFrame = null;
            E<Image>("CrImage").Source = null;
            if (HasCropSource) SetCrop(CropBox.Centered(source.Width, source.Height, CropRatio()));
            else
            {
                cropShown = new CropBox();
                WriteCropBoxes();
                DrawCrop();
            }
        }

        void SetCrop(CropBox box)
        {
            cropShown = box;
            WriteCropBoxes();
            DrawCrop();
        }

        void WriteCropBoxes()
        {
            cropWriting = true;
            bool any = cropShown.Width > 0;
            E<TextBox>("CrX").Text = any ? cropShown.X.ToString(CultureInfo.InvariantCulture) : "";
            E<TextBox>("CrY").Text = any ? cropShown.Y.ToString(CultureInfo.InvariantCulture) : "";
            E<TextBox>("CrW").Text = any ? cropShown.Width.ToString(CultureInfo.InvariantCulture) : "";
            E<TextBox>("CrH").Text = any ? cropShown.Height.ToString(CultureInfo.InvariantCulture) : "";
            cropWriting = false;
        }

        bool TryNumber(string box, out int value) { return int.TryParse(Txt(box), out value); }

        bool TypedCrop(out CropBox box)
        {
            int x = 0, y = 0, w = 0, h = 0;
            bool ok = TryNumber("CrX", out x) && TryNumber("CrY", out y) && TryNumber("CrW", out w) && TryNumber("CrH", out h);
            box = ok ? new CropBox(x, y, w, h) : new CropBox();
            return ok;
        }

        void CropTyped()
        {
            CropBox box;
            if (!HasCropSource || !TypedCrop(out box) || !box.Fits(source.Width, source.Height)) return;
            cropShown = box;
            DrawCrop();
        }

        CropJob Crop()
        {
            CropBox box;
            if (!TypedCrop(out box)) throw new UserError("err_number");
            var job = new CropJob { Source = source, Box = box, Codec = CodecOf("Cr"), Qp = Qp("Cr"), Container = On("CrMkv") ? Container.Mkv : Container.Mp4 };
            job.Validate();
            return job;
        }

        void ShowCrop()
        {
            if (tool != "Crop") return;
            CropTyped();
            DrawCrop();
            if (HasCropSource && cropFrame != source.Path) LoadCropFrame();
        }

        void LoadCropFrame()
        {
            if (tool != "Crop" || !HasCropSource || ff == null || !ff.Found) return;
            cropFrame = source.Path;
            int generation = ++cropGeneration;
            string exe = ff.FFmpeg, input = source.Path;
            double at = source.Duration * E<Slider>("CrPos").Value / 100 * SnapshotEndFactor;
            string png = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "clipknife_crop_" + Guid.NewGuid().ToString("N") + ".png");
            Task.Factory.StartNew(() =>
            {
                bool made = false;
                try { made = Thumbnails.Render(exe, input, at, png, 1280, true); }
                catch (Exception logged) { Log.Error("MainView.Crop#1", logged); }
                Post(() =>
                {
                    try
                    {
                        if (!made || generation != cropGeneration || !HasCropSource || source.Path != input) return;
                        var bmp = new BitmapImage();
                        bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.UriSource = new Uri(png); bmp.EndInit();
                        E<Image>("CrImage").Source = bmp;
                    }
                    catch (Exception logged) { Log.Error("MainView.Crop#2", logged); }
                    finally
                    {
                        try { File.Delete(png); }
                        catch (Exception logged) { Log.Error("MainView.Crop#3", logged); }
                    }
                });
            });
        }

        void DrawCrop()
        {
            var canvas = E<Canvas>("CrCanvas");
            var stage = E<Border>("CrStage");
            var label = E<TextBlock>("CrInfo");
            bool ready = HasCropSource && cropShown.Width > 0 && stage.ActualWidth > 0;
            canvas.Visibility = E<Image>("CrImage").Visibility = ready ? Visibility.Visible : Visibility.Hidden;
            label.Text = HasCropSource && cropShown.Width > 0
                ? T_("crop_result", cropShown.Width, cropShown.Height, source.Width, source.Height) : T_("crop_none");
            if (!ready) return;

            cropScale = Math.Min((stage.ActualWidth - 16) / source.Width, (stage.Height - 16) / source.Height);
            if (cropScale <= 0) return;
            double width = source.Width * cropScale, height = source.Height * cropScale;
            canvas.Width = width;
            canvas.Height = height;
            var image = E<Image>("CrImage");
            image.Width = width;
            image.Height = height;

            var inner = new Rect(cropShown.X * cropScale, cropShown.Y * cropScale, cropShown.Width * cropScale, cropShown.Height * cropScale);
            var shade = new GeometryGroup { FillRule = FillRule.EvenOdd };
            shade.Children.Add(new RectangleGeometry(new Rect(0, 0, width, height)));
            shade.Children.Add(new RectangleGeometry(inner));
            cropShade.Data = shade;
            Place(cropBorder, inner.X, inner.Y);
            cropBorder.Width = inner.Width;
            cropBorder.Height = inner.Height;
            for (int i = 0; i < cropHandles.Length; i++)
                Place(cropHandles[i], inner.X + inner.Width * (CropGrips[i, 0] + 1) / 2 - 5, inner.Y + inner.Height * (CropGrips[i, 1] + 1) / 2 - 5);
        }

        static void Place(UIElement element, double x, double y)
        {
            Canvas.SetLeft(element, x);
            Canvas.SetTop(element, y);
        }

        bool CropHit(Point p, out int edgeX, out int edgeY)
        {
            const double reach = 9;
            double left = cropShown.X * cropScale, right = left + cropShown.Width * cropScale;
            double top = cropShown.Y * cropScale, bottom = top + cropShown.Height * cropScale;
            edgeX = edgeY = 0;
            if (p.X < left - reach || p.X > right + reach || p.Y < top - reach || p.Y > bottom + reach) return false;
            double toLeft = Math.Abs(p.X - left), toRight = Math.Abs(p.X - right), toTop = Math.Abs(p.Y - top), toBottom = Math.Abs(p.Y - bottom);
            if (Math.Min(toLeft, toRight) <= reach) edgeX = toLeft < toRight ? -1 : 1;
            if (Math.Min(toTop, toBottom) <= reach) edgeY = toTop < toBottom ? -1 : 1;
            return true;
        }

        void CropPress(object sender, MouseButtonEventArgs e)
        {
            if (!HasCropSource || cropShown.Width <= 0 || cropScale <= 0) return;
            var canvas = (Canvas)sender;
            canvas.Focus();
            cropFrom = e.GetPosition(canvas);
            if (CropHit(cropFrom, out cropEdgeX, out cropEdgeY))
            {
                cropStart = cropShown;
                cropMoving = cropEdgeX == 0 && cropEdgeY == 0;
            }
            else
            {
                cropStart = new CropBox((int)(cropFrom.X / cropScale), (int)(cropFrom.Y / cropScale), 0, 0);
                cropMoving = false;
                cropEdgeX = cropEdgeY = 2;
            }
            cropDragging = canvas.CaptureMouse();
            e.Handled = true;
        }

        void CropDrag(object sender, MouseEventArgs e)
        {
            if (!HasCropSource || cropScale <= 0) return;
            var canvas = (Canvas)sender;
            var p = e.GetPosition(canvas);
            if (!cropDragging)
            {
                int x, y;
                bool inside = CropHit(p, out x, out y);
                canvas.Cursor = !inside ? Cursors.Cross : x == 0 && y == 0 ? Cursors.SizeAll : x == 0 ? Cursors.SizeNS :
                    y == 0 ? Cursors.SizeWE : x == y ? Cursors.SizeNWSE : Cursors.SizeNESW;
                return;
            }
            double dx = (p.X - cropFrom.X) / cropScale, dy = (p.Y - cropFrom.Y) / cropScale;
            if (cropMoving) SetCrop(cropStart.Moved(dx, dy, source.Width, source.Height));
            else if (cropEdgeX == 2)
            {
                if (Math.Abs(p.X - cropFrom.X) < 4 && Math.Abs(p.Y - cropFrom.Y) < 4) return;
                SetCrop(cropStart.Resized(dx < 0 ? -1 : 1, dy < 0 ? -1 : 1, dx, dy, CropRatio(), source.Width, source.Height));
            }
            else SetCrop(cropStart.Resized(cropEdgeX, cropEdgeY, dx, dy, CropRatio(), source.Width, source.Height));
        }
    }
}
