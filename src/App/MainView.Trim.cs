using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Rectangle = System.Windows.Shapes.Rectangle;
using System.Windows.Threading;
using ClipKnife.Core;

namespace ClipKnife.App
{
    public partial class MainView
    {
        const int FilmCount = 12;
        const double MinCut = 0.1;

        double trStart, trEnd, trHead;
        bool trSync, trBuilt, trBusy, trDirty;
        string trMode, trFolder;
        int trGen, trSeq;
        DispatcherTimer trDelay;
        Rectangle trShadeL, trShadeR, trFrame, trPlay;
        Border trHandleS, trHandleE;
        bool trReady, trPlaying;
        DispatcherTimer trClock;
        System.Diagnostics.Process trProxy;

        double TrimLength { get { return source == null ? 0 : source.Duration; } }

        static string Stamp(double seconds)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
            string tail = string.Format("{0:00}.{1:00}", t.Seconds, t.Milliseconds / 10);
            return t.TotalHours >= 1 ? string.Format("{0}:{1:00}:{2}", (int)t.TotalHours, t.Minutes, tail) : string.Format("{0}:{1}", t.Minutes, tail);
        }

        void WireTrim()
        {
            var line = E<Grid>("TrTimeline");
            line.SizeChanged += (s, e) => LayoutTrim();
            line.MouseLeftButtonDown += TrimDown;
            line.MouseMove += TrimMove;
            line.MouseLeftButtonUp += (s, e) => { trMode = null; line.ReleaseMouseCapture(); };
            line.PreviewKeyDown += TrimKey;
            Click("TrSetStart", () => { SetStartHere(); line.Focus(); });
            Click("TrSetEnd", () => { SetEndHere(); line.Focus(); });
            Click("TrBack1", () => { Nudge(-1); line.Focus(); });
            Click("TrFwd1", () => { Nudge(1); line.Focus(); });
            Click("TrBackF", () => { Nudge(-1 / FrameRate()); line.Focus(); });
            Click("TrFwdF", () => { Nudge(1 / FrameRate()); line.Focus(); });
            Click("TrPlay", () => { TogglePlay(); line.Focus(); });
            Click("TrFrame", SaveFrame);
            var player = E<MediaElement>("TrPlayer");
            player.MediaOpened += (s, e) => PlayerOpened();
            player.MediaFailed += (s, e) => PlayerFailed();
            E<CheckBox>("TrSound").Click += (s, e) => player.IsMuted = !E<CheckBox>("TrSound").IsChecked.GetValueOrDefault();
            trClock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TrimClockMs) };
            trClock.Tick += (s, e) => PlayTick();
            E<TextBox>("TrStart").TextChanged += (s, e) => TrimFromText(true);
            E<TextBox>("TrEnd").TextChanged += (s, e) => TrimFromText(false);
            trDelay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TrimPreviewDebounceMs) };
            trDelay.Tick += (s, e) => { trDelay.Stop(); RequestFrame(true); };
            trSettle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TrimSettleMs) };
            trSettle.Tick += (s, e) => { trSettle.Stop(); RequestFrame(false); };
        }

        double FrameRate() { return source != null && source.Fps > 1 ? source.Fps : 30; }

        void BuildTrimCanvas()
        {
            if (trBuilt) return;
            trBuilt = true;
            var canvas = E<Canvas>("TrCanvas");
            var shade = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0));
            var accent = (Brush)Window.TryFindResource("Accent") ?? Brushes.Orange;
            trShadeL = new Rectangle { Fill = shade, Height = 64 };
            trShadeR = new Rectangle { Fill = shade, Height = 64 };
            trFrame = new Rectangle { Stroke = accent, StrokeThickness = 3, Height = 64, Fill = Brushes.Transparent };
            trPlay = new Rectangle { Fill = Brushes.White, Width = 2, Height = 74 };
            trHandleS = Handle(accent, new CornerRadius(6, 0, 0, 6));
            trHandleE = Handle(accent, new CornerRadius(0, 6, 6, 0));
            foreach (UIElement e in new UIElement[] { trShadeL, trShadeR, trFrame, trPlay, trHandleS, trHandleE }) canvas.Children.Add(e);
            Canvas.SetTop(trPlay, -5);
            Canvas.SetTop(trHandleS, -4);
            Canvas.SetTop(trHandleE, -4);
        }

        static Border Handle(Brush fill, CornerRadius radius)
        {
            return new Border
            {
                Width = 14, Height = 72, Background = fill, CornerRadius = radius,
                Child = new Rectangle { Width = 3, Height = 24, RadiusX = 1.5, RadiusY = 1.5, Fill = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
        }

        void StartTrim()
        {
            BuildTrimCanvas();
            double length = TrimLength;
            trStart = Math.Max(0, Math.Min(length, Fmt.ParseTime(Txt("TrStart"))));
            trEnd = Fmt.ParseTime(Txt("TrEnd"));
            if (trEnd <= trStart || trEnd > length) trEnd = length;
            trHead = trStart;
            trFolder = System.IO.Path.Combine(Path.GetTempPath(), "clipknife_frames_" + Guid.NewGuid().ToString("N"));
            try { Directory.CreateDirectory(trFolder); thumbFolders.Add(trFolder); }
            catch (Exception) { trFolder = null; }
            trGen++;
            Refresh();
            RequestFrame(false);
            PreparePlayer();
        }

        void StopTrim()
        {
            trGen++;
            trBusy = trDirty = false;
            if (trDelay != null) trDelay.Stop();
            if (trSettle != null) trSettle.Stop();
            var image = E<Image>("TrImage");
            image.Source = null;
            StopPlayer();
        }

        void LayoutTrim()
        {
            if (!trBuilt || source == null || TrimLength <= 0) return;
            double w = E<Grid>("TrTimeline").ActualWidth, length = TrimLength;
            if (w <= 0) return;
            double xs = trStart / length * w, xe = trEnd / length * w, xh = trHead / length * w;
            Canvas.SetLeft(trShadeL, 0); trShadeL.Width = Math.Max(0, xs);
            Canvas.SetLeft(trShadeR, xe); trShadeR.Width = Math.Max(0, w - xe);
            Canvas.SetLeft(trFrame, xs); trFrame.Width = Math.Max(0, xe - xs);
            Canvas.SetLeft(trHandleS, xs - 14 + 3);
            Canvas.SetLeft(trHandleE, xe - 3);
            Canvas.SetLeft(trPlay, xh - 1);
        }

        void Refresh()
        {
            LayoutTrim();
            E<TextBlock>("TrClock").Text = Stamp(trHead) + " / " + Stamp(TrimLength);
            E<TextBlock>("TrPlayText").Text = T_(trPlaying ? "trim_pause" : "trim_play");
            E<System.Windows.Shapes.Path>("TrPlayIcon").Data = Geometry.Parse(trPlaying ? "M0,0 H3.6 V12 H0 Z M6.4,0 H10 V12 H6.4 Z" : "M0,0 L10,6 L0,12 Z");
            E<TextBlock>("TrLength").Text = T_("trim_selected", Stamp(trEnd - trStart));
        }

        void WriteBoxes()
        {
            trSync = true;
            E<TextBox>("TrStart").Text = Stamp(trStart);
            E<TextBox>("TrEnd").Text = Stamp(trEnd);
            trSync = false;
        }

        void TrimFromText(bool startBox)
        {
            if (trSync || source == null || !source.HasVideo || E<StackPanel>("TrStrip").Visibility != Visibility.Visible) return;
            double length = TrimLength;
            double value = Fmt.ParseTime(Txt(startBox ? "TrStart" : "TrEnd"));
            if (value < 0) return;
            value = Math.Min(value, length);
            if (startBox) { if (value > trEnd - MinCut) return; trStart = value; }
            else { if (value < trStart + MinCut) return; trEnd = value; }
            trHead = value;
            Refresh();
            Schedule();
        }

        void TrimDown(object sender, MouseButtonEventArgs e)
        {
            var line = E<Grid>("TrTimeline");
            line.Focus();
            double w = line.ActualWidth, x = e.GetPosition(line).X, length = TrimLength;
            if (w <= 0 || length <= 0) return;
            double ds = Math.Abs(x - trStart / length * w), de = Math.Abs(x - trEnd / length * w);
            if (Math.Min(ds, de) <= 14) trMode = ds <= de ? "start" : "end";
            else trMode = "head";
            line.CaptureMouse();
            TrimTo(x);
            e.Handled = true;
        }

        void TrimMove(object sender, MouseEventArgs e)
        {
            if (trMode == null) return;
            TrimTo(e.GetPosition(E<Grid>("TrTimeline")).X);
        }

        void TrimTo(double x)
        {
            double w = E<Grid>("TrTimeline").ActualWidth, length = TrimLength;
            if (w <= 0 || length <= 0) return;
            double t = Math.Round(Math.Max(0, Math.Min(1, x / w)) * length, 2);
            if (trMode == "start") { trStart = Math.Min(t, trEnd - MinCut); trStart = Math.Max(0, trStart); trHead = trStart; WriteBoxes(); }
            else if (trMode == "end") { trEnd = Math.Max(t, trStart + MinCut); trEnd = Math.Min(length, trEnd); trHead = trEnd; WriteBoxes(); }
            else trHead = t;
            Refresh();
            Schedule();
        }

        void SetStartHere()
        {
            trStart = Math.Max(0, Math.Min(trHead, trEnd - MinCut));
            WriteBoxes();
            Refresh();
        }

        void SetEndHere()
        {
            trEnd = Math.Min(TrimLength, Math.Max(trHead, trStart + MinCut));
            WriteBoxes();
            Refresh();
        }

        void Nudge(double seconds)
        {
            trHead = Math.Round(Math.Max(0, Math.Min(TrimLength, trHead + seconds)), 3);
            Refresh();
            Schedule();
        }

        void TrimKey(object sender, KeyEventArgs e)
        {
            bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
            switch (e.Key)
            {
                case Key.Left: Nudge(shift ? -1 : -1 / FrameRate()); break;
                case Key.Right: Nudge(shift ? 1 : 1 / FrameRate()); break;
                case Key.Space: TogglePlay(); break;
                case Key.I: SetStartHere(); break;
                case Key.O: SetEndHere(); break;
                case Key.Home: trHead = trStart; Refresh(); Schedule(); break;
                case Key.End: trHead = trEnd; Refresh(); Schedule(); break;
                default: return;
            }
            e.Handled = true;
        }

        void Schedule()
        {
            if (trReady) { SeekPlayer(); return; }
            if (trDelay == null) return;
            trDelay.Stop();
            trDelay.Start();
            trSettle.Stop();
            trSettle.Start();
        }

        public static bool TooHeavyForPlayer(MediaInfo info)
        {
            return PreviewProxy.IsHeavy(info);
        }

        static bool Native(MediaInfo info)
        {
            if (TooHeavyForPlayer(info)) return false;
            string ext = System.IO.Path.GetExtension(info.Path).ToLowerInvariant();
            if (ext != ".mp4" && ext != ".m4v" && ext != ".mov") return false;
            foreach (var s in info.Streams)
            {
                if (s.Type == "video" && !s.CoverArt && s.Codec != "h264") return false;
                if (s.Type == "audio" && s.Codec != "aac" && s.Codec != "mp3") return false;
            }
            return true;
        }

        void PreparePlayer()
        {
            if (source == null || !source.HasVideo || ff == null || !ff.Found || trFolder == null) return;
            if (Native(source)) { OpenPlayer(source.Path); return; }
            BuildProxy();
        }

        void OpenPlayer(string path)
        {
            var player = E<MediaElement>("TrPlayer");
            player.IsMuted = !E<CheckBox>("TrSound").IsChecked.GetValueOrDefault();
            player.Source = new Uri(path);
            player.Play();
            player.Pause();
        }

        void PlayerOpened()
        {
            var player = E<MediaElement>("TrPlayer");
            trReady = true;
            player.Visibility = Visibility.Visible;
            E<Image>("TrImage").Visibility = Visibility.Collapsed;
            player.Position = TimeSpan.FromSeconds(trHead);
        }

        void PlayerFailed()
        {
            trReady = false;
            trPlaying = false;
            var player = E<MediaElement>("TrPlayer");
            player.Visibility = Visibility.Collapsed;
            E<Image>("TrImage").Visibility = Visibility.Visible;
            if (source != null && !trTried && !System.IO.Path.GetFileName(player.Source == null ? "" : player.Source.LocalPath).Equals("preview.mp4"))
            {
                trTried = true;
                BuildProxy();
            }
            Refresh();
        }

        bool trTried, trDirtyFast;
        DispatcherTimer trSettle;

        void BuildProxy()
        {
            var original = source;
            if (original == null || trFolder == null) return;
            string proxy = System.IO.Path.Combine(trFolder, "preview.mp4"), exe = ff.FFmpeg, input = original.Path;
            int generation = trGen;
            E<TextBlock>("TrThumbHint").Text = T_("trim_preparing");
            Task.Factory.StartNew(() =>
            {
                bool made = false;
                foreach (bool hardware in new[] { true, false })
                {
                    if (made || generation != trGen) break;
                    try
                    {
                        var args = PreviewProxy.Arguments(input, proxy, TrimProxyHeight, hardware);
                        var p = Proc.Start(exe, args);
                        trProxy = p;
                        try { p.PriorityClass = ProcessPriorityClass.BelowNormal; }
                        catch (Exception logged) { Log.Error("MainView.Trim#priority", logged); }
                        p.StandardOutput.ReadToEndAsync();
                        var errors = p.StandardError.ReadToEndAsync();
                        p.WaitForExit();
                        made = p.ExitCode == 0 && File.Exists(proxy);
                        if (!made && generation == trGen) Log.Warn("Preview proxy failed (hardware=" + hardware + "): " + errors.Result);
                    }
                    catch (Exception logged) { Log.Error("MainView.Trim#1", logged); }
                }
                Post(() =>
                {
                    if (generation != trGen) return;
                    ShowThumbnailHint();
                    if (made) OpenPlayer(proxy);
                });
            }, TaskCreationOptions.LongRunning);
        }

        void StopPlayer()
        {
            trReady = false;
            trPlaying = false;
            trTried = false;
            if (trClock != null) trClock.Stop();
            try { if (trProxy != null && !trProxy.HasExited) trProxy.Kill(); }
            catch (Exception logged) { Log.Error("MainView.Trim#2", logged); }
            trProxy = null;
            var player = E<MediaElement>("TrPlayer");
            player.Stop();
            player.Source = null;
            player.Visibility = Visibility.Collapsed;
            E<Image>("TrImage").Visibility = Visibility.Visible;
        }

        void SeekPlayer()
        {
            if (trSeekTimer == null)
            {
                trSeekTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TrimSeekThrottleMs) };
                trSeekTimer.Tick += (s, e) => { trSeekTimer.Stop(); if (trSeekQueued) { trSeekQueued = false; ApplySeek(); trSeekTimer.Start(); } };
            }
            if (!trSeekTimer.IsEnabled) { ApplySeek(); trSeekTimer.Start(); trSeekQueued = false; }
            else trSeekQueued = true;
        }

        void ApplySeek()
        {
            trSeekAt = DateTime.UtcNow;
            E<MediaElement>("TrPlayer").Position = TimeSpan.FromSeconds(trHead);
        }

        DispatcherTimer trSeekTimer;
        bool trSeekQueued;
        DateTime trSeekAt = DateTime.MinValue;

        void TogglePlay()
        {
            if (!trReady) return;
            var player = E<MediaElement>("TrPlayer");
            trPlaying = !trPlaying;
            if (trPlaying)
            {
                if (trHead < trStart || trHead >= trEnd - 0.05) { trHead = trStart; SeekPlayer(); }
                player.Play();
                trClock.Start();
            }
            else
            {
                player.Pause();
                trClock.Stop();
            }
            Refresh();
        }

        void PlayTick()
        {
            if (!trReady || !trPlaying) return;
            var player = E<MediaElement>("TrPlayer");
            if ((DateTime.UtcNow - trSeekAt).TotalMilliseconds < TrimSeekSettleMs) return;
            double now = player.Position.TotalSeconds;
            if (now >= trEnd || now >= TrimLength - 0.02)
            {
                now = trStart;
                player.Position = TimeSpan.FromSeconds(now);
            }
            trHead = now;
            LayoutTrim();
            E<TextBlock>("TrClock").Text = Stamp(trHead) + " / " + Stamp(TrimLength);
        }

        void RequestFrame(bool fast)
        {
            if (source == null || ff == null || !ff.Found || trFolder == null || trReady) return;
            if (trBusy) { trDirty = true; trDirtyFast = fast; return; }
            trBusy = true;
            trDirty = false;
            int generation = trGen;
            double at = Math.Max(0, Math.Min(trHead, Math.Max(0, TrimLength - 0.05)));
            string exe = ff.FFmpeg, input = source.Path, png = System.IO.Path.Combine(trFolder, "f" + (trSeq++) + (fast ? ".jpg" : ".png"));
            Task.Factory.StartNew(() =>
            {
                bool made = false;
                try { made = Thumbnails.Render(exe, input, at, png, 960, fast); }
                catch (Exception logged) { Log.Error("MainView.Trim#3", logged); }
                Post(() =>
                {
                    trBusy = false;
                    if (generation != trGen) return;
                    if (made)
                    {
                        try
                        {
                            var bmp = new BitmapImage();
                            bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.UriSource = new Uri(png); bmp.EndInit();
                            E<Image>("TrImage").Source = bmp;
                        }
                        catch (Exception logged) { Log.Error("MainView.Trim#4", logged); }
                    }
                    if (trDirty) RequestFrame(trDirtyFast);
                });
            });
        }

        void SaveFrame()
        {
            if (running != null || source == null || !source.HasVideo || !EnsureFFmpeg()) return;
            string name = Path.GetFileNameWithoutExtension(source.Path) + "_" + Stamp(trHead).Replace(':', '-').Replace('.', '-');
            var d = new Microsoft.Win32.SaveFileDialog { Filter = T_("filter_image"), DefaultExt = ".png", FileName = name, InitialDirectory = Path.GetDirectoryName(source.Path) };
            if (!Modal(() => d.ShowDialog(Window) == true)) return;
            string target = d.FileName, video = source.Path, ffmpeg = ff.FFmpeg;
            double at = trHead, length = source.Duration;
            RunInBackground(ctx => Frames.Save(ffmpeg, video, at, length, target), () =>
            {
                Status("frame_saved", Path.GetFileName(target));
                lastOutput = target;
                E<Button>("Reveal").Visibility = Visibility.Visible;
            });
        }
    }
}
