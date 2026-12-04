using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using ClipKnife.Core;

namespace ClipKnife.App
{
    /// <summary>The single application window. The layout lives in MainWindow.xaml.</summary>
    public class MainView
    {
        public readonly Window Window;
        static readonly string[] Tools = { "Captions", "Compress", "Vertical", "Trim", "Gif", "Audio", "Convert", "Adjust", "Merge" };

        readonly string appDir = AppDomain.CurrentDomain.BaseDirectory;
        readonly Settings settings;
        readonly Encoders encoders = new Encoders();
        readonly List<MediaInfo> merge = new List<MediaInfo>();
        readonly Dictionary<Codec, bool> gpu = new Dictionary<Codec, bool>();
        FFmpegSetup ff;
        MediaInfo source;
        JobContext running;
        string tool = "Compress";
        string lastOutput;
        StudioServer studio;
        Release update;
        bool asking;

        public MainView(string[] args)
        {
            using (var s = Resource("MainWindow.xaml")) Window = (Window)XamlReader.Load(s);
            settings = Settings.Load(appDir);
            ff = FFmpegSetup.Locate(appDir);

            using (var s = Resource("logo.png"))
            {
                var bmp = new BitmapImage();
                bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.StreamSource = s; bmp.EndInit();
                E<Image>("Logo").Source = bmp;
                Window.Icon = bmp;
            }

            Strings.Language = settings.Get("language", CultureInfo.CurrentUICulture.Name.StartsWith("pt") ? "pt-BR" : "en");
            E<RadioButton>(Strings.Language == "pt-BR" ? "LangPt" : "LangEn").IsChecked = true;
            RestoreOptions();
            ApplyTheme();
            Wire();
            ApplyLanguage();
            SelectTool(Array.IndexOf(Tools, settings.Get("tool", "Compress")) >= 0 ? settings.Get("tool", "Compress") : "Compress");
            Status("st_ready");

            Window.ContentRendered += (s, e) =>
            {
                RefreshFFmpeg();
                CheckForUpdate();
                // Offer to fetch what is missing before the user runs into it.
                if (!ff.Found) DownloadFFmpeg();
                if (args.Length > 0 && ff.Found) Load(args[0]);
            };
        }

        static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
        T E<T>(string name) where T : class { return (T)(object)Window.FindName(name); }
        bool On(string name) { return E<ToggleButton>(name).IsChecked == true; }
        string Txt(string name) { return E<TextBox>(name).Text.Trim(); }
        static string T_(string key, params object[] a) { return Strings.Get(key, a); }

        // ---------- Setup ----------

        void Wire()
        {
            foreach (var t in Tools)
            {
                string name = t;
                E<RadioButton>("Nav" + t).Checked += (s, e) => SelectTool(name);
            }
            E<RadioButton>("LangEn").Checked += (s, e) => { Strings.Language = "en"; ApplyLanguage(); };
            E<RadioButton>("LangPt").Checked += (s, e) => { Strings.Language = "pt-BR"; ApplyLanguage(); };

            Click("InBrowse", () => { var f = PickFiles(false); if (f.Length > 0) Load(f[0]); });
            E<TextBox>("InPath").KeyDown += (s, e) => { if (e.Key == Key.Return) Load(Txt("InPath")); };
            Click("OutBrowse", PickOutput);
            Click("Go", Start);
            Click("Stop", () => { if (running != null) running.Cancel(); });
            Click("Reveal", () => { if (File.Exists(lastOutput)) Process.Start("explorer.exe", "/select,\"" + lastOutput + "\""); });
            Click("FfDownload", () => DownloadFFmpeg());
            Click("OpenStudio", OpenStudio);
            Click("UpdateButton", ApplyUpdate);

            foreach (int mb in new[] { 10, 20, 25, 30, 50, 180, 500 })
            {
                int v = mb;
                Click("Preset" + mb, () => { E<TextBox>("CmSize").Text = v.ToString(); E<RadioButton>("CmMB").IsChecked = true; Estimate(); });
            }
            E<TextBox>("CmSize").TextChanged += (s, e) => Estimate();
            foreach (var n in new[] { "CmMB", "CmGB", "CmH264", "CmHevc", "CmAv1", "CmScale" })
                E<ToggleButton>(n).Click += (s, e) => Estimate();

            foreach (var z in new[] { "100", "118", "135", "155" })
            {
                string v = z.Insert(1, ".");
                E<RadioButton>("VtZ" + z).Checked += (s, e) => E<TextBox>("VtZoom").Text = v;
            }
            Click("VtPreview", Preview);

            foreach (var n in new[] { "TrFast", "TrPrecise", "CvRemux", "CvReencode" }) E<RadioButton>(n).Checked += (s, e) => { Toggles(); SuggestOutput(); };
            foreach (var n in new[] { "CvMp4", "CvMkv", "CvMov", "AuMp3", "AuM4a", "AuWav" }) E<RadioButton>(n).Checked += (s, e) => SuggestOutput();
            Toggles();

            Click("MgAdd", () => AddToMerge(PickFiles(true)));
            Click("MgRemove", () => { int i = E<ListBox>("MgList").SelectedIndex; if (i >= 0) { merge.RemoveAt(i); RefreshMerge(i); } });
            Click("MgClear", () => { merge.Clear(); RefreshMerge(-1); });
            Click("MgUp", () => Move(-1));
            Click("MgDown", () => Move(1));

            Window.PreviewDragOver += (s, e) =>
            {
                e.Effects = running == null && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            Window.PreviewDrop += (s, e) =>
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                e.Handled = true;
                if (files == null || files.Length == 0 || running != null) return;
                if (tool == "Merge") AddToMerge(files); else Load(files[0]);
            };
            Window.Closing += (s, e) =>
            {
                if (running != null)
                {
                    if (!Ask(T_("ask_quit"))) { e.Cancel = true; return; }
                    var job = running;
                    job.Cancel();
                    // Give the worker a moment to delete its temporary folder.
                    if (worker != null) try { worker.Wait(4000); } catch (AggregateException) { }
                }
                if (studio != null)
                {
                    if (studio.Exporting && !Ask(T_("ask_quit"))) { e.Cancel = true; return; }
                    studio.Dispose();
                }
                SaveOptions();
            };
        }

        void Click(string name, Action a) { E<Button>(name).Click += (s, e) => a(); }

        static readonly string[] Remembered = { "CmSize", "CmMB", "CmGB", "CmH264", "CmHevc", "CmAv1", "CmScale",
            "VtZoom", "VtX", "VtY", "VtBlur", "VtBlurBg", "VtBlackBg", "VtH264", "VtHevc", "VtQHigh", "VtQMid", "VtQLow",
            "GfW320", "GfW480", "GfW720", "GfF10", "GfF15", "GfF24", "AuMp3", "AuM4a", "AuWav" };

        void RestoreOptions()
        {
            foreach (var n in Remembered)
            {
                string v = settings.Get(n, null);
                if (v == null) continue;
                var box = Window.FindName(n) as TextBox;
                if (box != null) box.Text = v;
                else E<ToggleButton>(n).IsChecked = v == "1";
            }
        }

        void SaveOptions()
        {
            foreach (var n in Remembered)
            {
                var box = Window.FindName(n) as TextBox;
                settings.Set(n, box != null ? box.Text : (On(n) ? "1" : "0"));
            }
            settings.Set("language", Strings.Language);
            settings.Set("tool", tool);
            settings.Save();
        }

        void ApplyTheme()
        {
            object light = null;
            try { light = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0); }
            catch (Exception) { }
            if (!(light is int) || (int)light == 0) return;
            string[,] colors = { { "Bg", "#F5F5F7" }, { "Side", "#EAEAEE" }, { "Text", "#1A1A1A" }, { "Sub", "#A0000000" },
                { "CardBg", "#FFFFFF" }, { "Line", "#22000000" }, { "Ctl", "#0A000000" }, { "Hover", "#14000000" } };
            for (int i = 0; i < colors.GetLength(0); i++)
                Window.Resources[colors[i, 0]] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i, 1]));
        }

        void ApplyLanguage()
        {
            foreach (var k in Strings.Keys) Window.Resources[k] = Strings.Get(k);
            E<TextBlock>("Heading").Text = T_("nav_" + tool.ToLowerInvariant());
            E<TextBlock>("VersionLabel").Text = "ClipKnife " + BuildInfo.Version;
            if (update != null) E<Button>("UpdateButton").Content = T_("upd_button", update.Version);
            ShowInfo();
            Estimate();
            ShowFFmpegState();
            Status("st_ready");
        }

        void SelectTool(string name)
        {
            tool = name;
            E<RadioButton>("Nav" + name).IsChecked = true;
            foreach (var t in Tools) E<Border>("Page" + t).Visibility = t == name ? Visibility.Visible : Visibility.Collapsed;
            E<TextBlock>("Heading").Text = T_("nav_" + name.ToLowerInvariant());
            E<Border>("SourceCard").Visibility = name == "Merge" ? Visibility.Collapsed : Visibility.Visible;
            E<ScrollViewer>("Pages").ScrollToTop();
            // The studio has its own export controls.
            var own = name == "Captions" ? Visibility.Collapsed : Visibility.Visible;
            E<StackPanel>("OutArea").Visibility = own;
            E<Button>("Go").Visibility = own;
            E<Button>("Reveal").Visibility = Visibility.Collapsed;
            SuggestOutput();
        }

        void Toggles()
        {
            E<StackPanel>("TrEncode").Visibility = On("TrPrecise") ? Visibility.Visible : Visibility.Collapsed;
            E<StackPanel>("CvEncode").Visibility = On("CvReencode") ? Visibility.Visible : Visibility.Collapsed;
        }

        // ---------- FFmpeg ----------

        void ShowFFmpegState()
        {
            if (ff == null) return;
            E<TextBlock>("FfState").Text = T_(ff.Found ? "st_ff_ok" : "st_ff_missing");
            E<Button>("FfDownload").Visibility = ff.Found ? Visibility.Collapsed : Visibility.Visible;
            var label = E<TextBlock>("GpuState");
            if (!ff.Found) { label.Text = ""; return; }
            if (gpu.Count < 3) { label.Text = T_("gpu_checking"); return; }
            var ok = new List<string>();
            if (gpu[Codec.H264]) ok.Add("H.264");
            if (gpu[Codec.Hevc]) ok.Add("HEVC");
            if (gpu[Codec.Av1]) ok.Add("AV1");
            label.Text = ok.Count > 0 ? T_("gpu_ok", string.Join(", ", ok.ToArray())) : T_("gpu_none");
        }

        void RefreshFFmpeg()
        {
            ff = FFmpegSetup.Locate(appDir);
            gpu.Clear();
            ShowFFmpegState();
            if (!ff.Found) return;
            string exe = ff.FFmpeg;
            Task.Factory.StartNew(() =>
            {
                var found = new Dictionary<Codec, bool>();
                foreach (Codec c in Enum.GetValues(typeof(Codec)))
                {
                    try { found[c] = encoders.Works(exe, c); } catch (Exception) { found[c] = false; }
                }
                Post(() =>
                {
                    foreach (var kv in found) gpu[kv.Key] = kv.Value;
                    // AV1 needs a recent GPU (RX 7000 or newer), so hide it when unsupported.
                    E<RadioButton>("CmAv1").Visibility = gpu[Codec.Av1] ? Visibility.Visible : Visibility.Collapsed;
                    if (!gpu[Codec.Av1] && On("CmAv1")) E<RadioButton>("CmHevc").IsChecked = true;
                    ShowFFmpegState();
                    OfferDriver();
                });
            });
        }

        const string DriverPage = "https://www.amd.com/en/support/download/drivers.html";

        /// <summary>Asked only until the user declines once.</summary>
        void OfferDriver()
        {
            if (gpu[Codec.H264] || gpu[Codec.Hevc] || gpu[Codec.Av1] || running != null) return;
            if (settings.Get("driver_prompt", "1") != "1") return;
            if (Ask(T_("drv_ask"))) Process.Start(DriverPage);
            else { settings.Set("driver_prompt", "0"); settings.Save(); }
        }

        bool EnsureFFmpeg()
        {
            if (ff.Found) return true;
            DownloadFFmpeg();
            return false;
        }

        void DownloadFFmpeg()
        {
            if (running != null || !Ask(T_("ff_ask"))) return;
            RunInBackground(ctx => FFmpegSetup.Download(appDir, ctx), () => { Status("ff_done"); RefreshFFmpeg(); });
        }

        // ---------- Files ----------

        string[] PickFiles(bool many)
        {
            var d = new OpenFileDialog { Multiselect = many, Filter = "Video / Audio|*.mp4;*.mkv;*.mov;*.avi;*.webm;*.m4v;*.ts;*.wmv;*.flv;*.gif;*.mp3;*.m4a;*.wav|*.*|*.*" };
            return d.ShowDialog(Window) == true ? d.FileNames : new string[0];
        }

        MediaInfo Read(string path)
        {
            path = path.Trim().Trim('"');
            if (!File.Exists(path)) { Fail("err_not_found"); return null; }
            if (!EnsureFFmpeg()) return null;
            Window.Cursor = Cursors.Wait;
            try
            {
                var info = MediaInfo.Probe(ff.FFprobe, Path.GetFullPath(path));
                if (info.Duration <= 0 || (!info.HasVideo && !info.HasAudio)) { Fail("err_not_media"); return null; }
                return info;
            }
            catch (Exception) { Fail("err_not_media"); return null; }
            finally { Window.Cursor = null; }
        }

        void Load(string path)
        {
            if (running != null) return;
            var info = Read(path);
            if (info == null) return;
            source = info;
            E<TextBox>("InPath").Text = info.Path;
            E<TextBox>("TrEnd").Text = Fmt.N(Math.Floor(info.Duration * 10) / 10);
            E<TextBox>("TrStart").Text = "0";
            E<Image>("VtImage").Source = null;
            E<Button>("Reveal").Visibility = Visibility.Collapsed;
            E<ProgressBar>("Bar").Value = 0;
            ShowInfo();
            Estimate();
            SuggestOutput();
            Status("st_loaded");
        }

        void ShowInfo()
        {
            var label = E<TextBlock>("InInfo");
            if (source == null) { label.Text = T_("no_file"); return; }
            string video = source.HasVideo ? string.Format("  ·  {0}×{1}  ·  {2:0.##} fps", source.Width, source.Height, source.Fps) : "";
            label.Text = Fmt.Time(source.Duration) + video + "  ·  " + Fmt.Size(source.Bytes) + (source.HasAudio ? "" : "  ·  " + T_("no_audio_tag"));
        }

        void SuggestOutput()
        {
            var first = tool == "Merge" ? (merge.Count > 0 ? merge[0] : null) : source;
            var box = E<TextBox>("OutPath");
            if (first == null) { box.Text = ""; return; }
            string suffix, ext = ".mp4";
            switch (tool)
            {
                case "Compress": suffix = "_compressed"; break;
                case "Vertical": suffix = "_9x16"; break;
                case "Trim":
                    suffix = "_trim";
                    if (!On("TrPrecise")) ext = Path.GetExtension(first.Path);
                    break;
                case "Gif": suffix = ""; ext = ".gif"; break;
                case "Audio": suffix = "_audio"; ext = On("AuWav") ? ".wav" : On("AuM4a") ? ".m4a" : ".mp3"; break;
                case "Convert": suffix = "_converted"; ext = On("CvMkv") ? ".mkv" : On("CvMov") ? ".mov" : ".mp4"; break;
                case "Adjust": suffix = "_adjusted"; break;
                default: suffix = "_merged"; break;
            }
            string dir = Path.GetDirectoryName(first.Path), name = Path.GetFileNameWithoutExtension(first.Path) + suffix;
            string result = Path.Combine(dir, name + ext);
            for (int i = 2; File.Exists(result); i++) result = Path.Combine(dir, name + "_" + i + ext);
            box.Text = result;
        }

        void PickOutput()
        {
            var d = new SaveFileDialog { OverwritePrompt = false };
            string current = Txt("OutPath");
            if (current.Length > 0)
            {
                try
                {
                    d.InitialDirectory = Path.GetDirectoryName(current);
                    d.FileName = Path.GetFileName(current);
                    d.DefaultExt = Path.GetExtension(current);
                    d.Filter = "*" + d.DefaultExt + "|*" + d.DefaultExt;
                }
                catch (ArgumentException) { }
            }
            if (d.ShowDialog(Window) == true) E<TextBox>("OutPath").Text = d.FileName;
        }

        void AddToMerge(string[] files)
        {
            foreach (var f in files)
            {
                var info = Read(f);
                if (info == null) continue;
                if (!info.HasVideo) { Fail("err_need_video"); continue; }
                merge.Add(info);
            }
            RefreshMerge(merge.Count - 1);
        }

        void RefreshMerge(int select)
        {
            var list = E<ListBox>("MgList");
            list.Items.Clear();
            foreach (var m in merge) list.Items.Add(Path.GetFileName(m.Path) + "   (" + Fmt.Time(m.Duration) + ")");
            list.SelectedIndex = Math.Min(select, merge.Count - 1);
            SuggestOutput();
        }

        void Move(int delta)
        {
            int i = E<ListBox>("MgList").SelectedIndex, j = i + delta;
            if (i < 0 || j < 0 || j >= merge.Count) return;
            var t = merge[i]; merge[i] = merge[j]; merge[j] = t;
            RefreshMerge(j);
        }

        // ---------- Options ----------

        Codec CodecOf(string prefix)
        {
            if (On(prefix + "Hevc")) return Codec.Hevc;
            var av1 = Window.FindName(prefix + "Av1") as RadioButton;
            return av1 != null && av1.IsChecked == true ? Codec.Av1 : Codec.H264;
        }

        int Qp(string prefix) { return On(prefix + "QHigh") ? 20 : On(prefix + "QMid") ? 24 : 29; }

        double Number(string name)
        {
            double v = MediaInfo.Num(Txt(name), double.NaN);
            if (double.IsNaN(v) || double.IsInfinity(v)) throw new UserError("err_number");
            return v;
        }

        double Time(string name)
        {
            double v = Fmt.ParseTime(Txt(name));
            if (v < 0) throw new UserError("err_range");
            return v;
        }

        double MaxBytes()
        {
            double v = MediaInfo.Num(Txt("CmSize"), 0);
            return v > 0 && v < 1e6 ? v * (On("CmGB") ? 1073741824.0 : 1048576.0) : 0;
        }

        void Estimate()
        {
            var label = E<TextBlock>("CmEstimate");
            if (source == null || !source.HasVideo) { label.Text = T_("est_none"); return; }
            double max = MaxBytes();
            if (max <= 0) { label.Text = T_("est_bad"); return; }
            var p = CompressJob.MakePlan(source, max, CodecOf("Cm"), On("CmScale"));
            if (p.VideoKbps < CompressJob.MinKbps) { label.Text = T_("err_too_small"); return; }
            string s = T_("est", p.VideoKbps / 1000, p.AudioKbps);
            if (p.ScaleHeight > 0) s += "  ·  " + T_("est_scale", p.ScaleHeight);
            if (max >= source.Bytes) s += "  ·  " + T_("est_smaller");
            label.Text = s;
        }

        VerticalJob Vertical()
        {
            return new VerticalJob
            {
                Source = source, Codec = CodecOf("Vt"), Qp = Qp("Vt"),
                Zoom = Math.Max(1, Math.Min(4, Number("VtZoom"))),
                OffsetX = (int)Math.Max(-4000, Math.Min(4000, Number("VtX"))),
                OffsetY = (int)Math.Max(-4000, Math.Min(4000, Number("VtY"))),
                Blur = (int)Math.Max(0, Math.Min(60, Number("VtBlur"))),
                BlackBackground = On("VtBlackBg"), Preview10s = On("VtSample")
            };
        }

        /// <summary>Builds the job for the selected tool, or returns null if the user backs out.</summary>
        Job BuildJob()
        {
            if (tool == "Merge")
            {
                if (merge.Count < 2) throw new UserError("err_merge_count");
                return new MergeJob { Sources = new List<MediaInfo>(merge), Codec = CodecOf("Mg"), Qp = Qp("Mg") };
            }
            if (source == null) throw new UserError("err_no_file");
            if (tool != "Audio" && !source.HasVideo) throw new UserError("err_need_video");
            switch (tool)
            {
                case "Compress":
                    double max = MaxBytes();
                    if (max <= 0) throw new UserError("est_bad");
                    var codec = CodecOf("Cm");
                    if (CompressJob.MakePlan(source, max, codec, On("CmScale")).VideoKbps < CompressJob.MinKbps) throw new UserError("err_too_small");
                    if (max >= source.Bytes && !Ask(T_("ask_smaller"))) return null;
                    return new CompressJob { Source = source, MaxBytes = max, Codec = codec, AutoScale = On("CmScale") };
                case "Vertical": return Vertical();
                case "Trim": return new TrimJob { Source = source, Start = Time("TrStart"), End = Time("TrEnd"), Precise = On("TrPrecise"), Codec = CodecOf("Tr"), Qp = Qp("Tr") };
                case "Gif": return new GifJob { Source = source, Start = Time("GfStart"), Length = Number("GfLength"),
                    Width = On("GfW320") ? 320 : On("GfW720") ? 720 : 480, Fps = On("GfF10") ? 10 : On("GfF24") ? 24 : 15 };
                case "Audio": return new AudioJob { Source = source, Normalize = On("AuNorm"),
                    Format = On("AuWav") ? AudioFormat.Wav : On("AuM4a") ? AudioFormat.M4a : AudioFormat.Mp3 };
                case "Convert": return new ConvertJob { Source = source, Remux = On("CvRemux"), Codec = CodecOf("Cv"), Qp = Qp("Cv"),
                    MaxShortSide = On("CvR1080") ? 1080 : On("CvR720") ? 720 : On("CvR480") ? 480 : 0,
                    MaxFps = On("CvF60") ? 60 : On("CvF30") ? 30 : 0 };
                default: return new AdjustJob { Source = source, Speed = Number("AdSpeed"), Mirror = On("AdMirror"), Mute = On("AdMute"), Normalize = On("AdNorm"),
                    Rotate = On("AdRotR") ? Turn.Right : On("AdRotL") ? Turn.Left : On("AdRot180") ? Turn.Half : Turn.None,
                    Codec = CodecOf("Ad"), Qp = Qp("Ad") };
            }
        }

        /// <summary>True when the job will use the GPU, so an unsupported codec can be reported early.</summary>
        bool CodecSupported(Job job)
        {
            Codec? c = null;
            if (job is CompressJob) c = ((CompressJob)job).Codec;
            else if (job is VerticalJob) c = ((VerticalJob)job).Codec;
            else if (job is MergeJob) c = ((MergeJob)job).Codec;
            else if (job is TrimJob && ((TrimJob)job).Precise) c = ((TrimJob)job).Codec;
            else if (job is ConvertJob && !((ConvertJob)job).Remux) c = ((ConvertJob)job).Codec;
            else if (job is AdjustJob)
            {
                var a = (AdjustJob)job;
                if (a.Mirror || a.Rotate != Turn.None || Math.Abs(a.Speed - 1) > 0.001) c = a.Codec;
            }
            return c == null || !gpu.ContainsKey(c.Value) || gpu[c.Value];
        }

        // ---------- Caption studio ----------

        void OpenStudio()
        {
            if (!EnsureFFmpeg()) return;
            if (source == null || !source.HasVideo) { Fail("err_no_file"); return; }
            try
            {
                if (studio == null || studioVideo != source.Path)
                {
                    if (studio != null)
                    {
                        if (studio.Exporting && !Ask(T_("ask_quit"))) return;
                        studio.Dispose();
                    }
                    studio = new StudioServer(ff.FFmpeg, encoders, source, Resource);
                    studioVideo = source.Path;
                }
                studio.Language = Strings.Language;
                var box = E<TextBox>("StudioUrl");
                box.Text = studio.Url;
                box.Visibility = Visibility.Visible;
                OpenAppWindow(studio.Url);
            }
            catch (Exception ex) { Fail("err_generic"); MessageBox.Show(Window, ex.Message, "ClipKnife"); }
        }

        string studioVideo;

        /// <summary>Opens Edge as a chromeless window, falling back to the default browser.</summary>
        static void OpenAppWindow(string url)
        {
            var edge = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe", "", null) as string;
            if (edge != null && File.Exists(edge)) Process.Start(edge, "--app=" + url + " --start-maximized");
            else Process.Start(url);
        }

        // ---------- Updates ----------

        static string ExePath { get { return Assembly.GetExecutingAssembly().Location; } }

        void CheckForUpdate()
        {
            try { File.Delete(ExePath + ".old"); } catch (Exception) { }
            if (settings.Get("auto_update", "1") != "1") return;
            Task.Factory.StartNew(() =>
            {
                // Being offline or rate limited must never disturb the user.
                try
                {
                    var found = Updater.Check(BuildInfo.Repository, BuildInfo.Version);
                    if (found != null) Post(() =>
                    {
                        update = found;
                        var b = E<Button>("UpdateButton");
                        b.Content = T_("upd_button", found.Version);
                        b.Visibility = Visibility.Visible;
                        OfferUpdate();
                    });
                }
                catch (Exception) { }
            });
        }

        /// <summary>
        /// Asks for consent as soon as a new version is found, waiting while the app is busy.
        /// A declined version is not offered again; the sidebar button stays available.
        /// </summary>
        void OfferUpdate()
        {
            if (settings.Get("skipped_update", "") == update.Version.ToString()) return;
            if (running != null || asking || (studio != null && studio.Exporting))
            {
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                timer.Tick += (s, e) => { timer.Stop(); OfferUpdate(); };
                timer.Start();
                return;
            }
            ApplyUpdate();
        }

        void ApplyUpdate()
        {
            if (running != null || update == null || (studio != null && studio.Exporting)) return;
            if (!Ask(T_("upd_ask", update.Version, BuildInfo.Version)))
            {
                settings.Set("skipped_update", update.Version.ToString());
                settings.Save();
                return;
            }
            if (!FFmpegSetup.Writable(appDir)) { Process.Start(update.PageUrl); return; }
            string exe = ExePath;
            RunInBackground(ctx => Updater.Apply(update, exe, ctx), () =>
            {
                Process.Start(exe);
                Window.Close();
            });
        }

        // ---------- Running ----------

        Task worker;

        void Start()
        {
            if (running != null || !EnsureFFmpeg()) return;
            try
            {
                var job = BuildJob();
                if (job == null) return;
                if (!CodecSupported(job)) throw new UserError("err_encoder");
                string output = Txt("OutPath").Trim('"');
                if (output.Length == 0) throw new UserError("err_no_output");
                string ext = DefaultExtension(job);
                if (ext != null && !output.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) output += ext;
                else if (!Path.HasExtension(output)) output += ".mp4";
                output = Path.GetFullPath(output);
                if (File.Exists(output) && !Ask(T_("ask_overwrite", output))) return;
                E<TextBox>("OutPath").Text = output;
                job.FFmpeg = ff.FFmpeg;
                job.Output = output;
                job.Enc = encoders;
                SaveOptions();
                JobResult result = null;
                RunInBackground(ctx => result = job.Execute(ctx), () =>
                {
                    lastOutput = output;
                    string size = Fmt.Size(result.Bytes);
                    if (result.ScaledHeight > 0) size += " (" + T_("st_scaled", result.ScaledHeight) + ")";
                    Status("st_done", size, output);
                    E<ProgressBar>("Bar").Value = 100;
                    E<Button>("Reveal").Visibility = Visibility.Visible;
                });
            }
            catch (UserError ex) { Fail(ex.Message); }
            catch (Exception ex) { Fail("err_generic"); MessageBox.Show(Window, ex.Message, "ClipKnife"); }
        }

        /// <summary>Extension forced by the tool, or null when any container is acceptable.</summary>
        static string DefaultExtension(Job job)
        {
            if (job is GifJob) return ".gif";
            if (job is AudioJob) { var f = ((AudioJob)job).Format; return f == AudioFormat.Mp3 ? ".mp3" : f == AudioFormat.M4a ? ".m4a" : ".wav"; }
            if (job is CompressJob || job is VerticalJob || job is MergeJob) return ".mp4";
            return null;
        }

        void Preview()
        {
            if (running != null || !EnsureFFmpeg()) return;
            if (source == null || !source.HasVideo) { Fail("err_no_file"); return; }
            try
            {
                var job = Vertical();
                job.FFmpeg = ff.FFmpeg;
                double at = source.Duration * E<Slider>("VtPos").Value / 100 * 0.98;
                string png = Path.Combine(Path.GetTempPath(), "clipknife_" + Guid.NewGuid().ToString("N") + ".png");
                Status("st_preview");
                RunInBackground(ctx => job.Snapshot(at, png), () =>
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.UriSource = new Uri(png); bmp.EndInit();
                    E<Image>("VtImage").Source = bmp;
                    try { File.Delete(png); } catch (IOException) { }
                    Status("st_ready");
                });
            }
            catch (UserError ex) { Fail(ex.Message); }
        }

        void RunInBackground(Action<JobContext> work, Action done)
        {
            var ctx = new JobContext();
            ctx.Progress = (pct, label) => Post(() =>
            {
                if (running != ctx) return;
                var parts = label.Split('|');
                string text = parts.Length > 1 ? T_(parts[0], parts[1]) : T_(parts[0]);
                E<ProgressBar>("Bar").Value = pct;
                Status("{0}", text + " · " + (int)pct + "%");
            });
            running = ctx;
            Busy(true);
            worker = Task.Factory.StartNew(() =>
            {
                Exception error = null;
                try { work(ctx); } catch (Exception ex) { error = ex; }
                Post(() =>
                {
                    running = null;
                    Busy(false);
                    E<ProgressBar>("Bar").Value = 0;
                    if (error == null) done();
                    else if (ctx.Cancelled) Status("st_cancelled");
                    else
                    {
                        var known = error as UserError;
                        string key = known != null ? known.Message : "err_generic";
                        string detail = known != null ? known.Detail : error.Message;
                        Fail(key);
                        if (detail.Length > 1500) detail = detail.Substring(detail.Length - 1500);
                        MessageBox.Show(Window, T_(key) + (detail.Length > 0 ? "\n\n" + detail : ""), "ClipKnife", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                });
            }, TaskCreationOptions.LongRunning);
        }

        void Post(Action a) { Window.Dispatcher.BeginInvoke(a); }

        void Busy(bool busy)
        {
            E<ScrollViewer>("Pages").IsEnabled = !busy;
            E<StackPanel>("Top").IsEnabled = !busy;
            E<StackPanel>("OutArea").IsEnabled = !busy;
            E<StackPanel>("NavPanel").IsEnabled = !busy;
            E<Button>("Go").IsEnabled = !busy;
            E<Button>("FfDownload").IsEnabled = !busy;
            E<Button>("UpdateButton").IsEnabled = !busy;
            E<Button>("Stop").Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            if (busy) E<Button>("Reveal").Visibility = Visibility.Collapsed;
        }

        void Status(string key, params object[] a)
        {
            var s = E<TextBlock>("Status");
            s.Text = key == "{0}" ? (string)a[0] : T_(key, a);
            s.ToolTip = s.Text;
            s.SetResourceReference(TextBlock.ForegroundProperty, "Sub");
        }

        void Fail(string key)
        {
            Status(key);
            E<TextBlock>("Status").Foreground = new SolidColorBrush(Color.FromRgb(255, 100, 110));
        }

        bool Ask(string text)
        {
            bool before = asking;
            asking = true;
            try { return MessageBox.Show(Window, text, "ClipKnife", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes; }
            finally { asking = before; }
        }
    }
}
