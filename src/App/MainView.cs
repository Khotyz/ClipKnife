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
    public partial class MainView
    {
        public readonly Window Window;
        static readonly string[] Tools = { "Captions", "Compress", "Vertical", "Trim", "Gif", "Audio", "Convert", "Adjust", "Merge", "Crop" };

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
            var launch = LaunchArgs.Parse(args, Tools);
            using (var s = Resource("MainWindow.xaml")) Window = (Window)XamlReader.Load(s);
            TitleBar.Apply(Window);
            settings = Settings.Load(appDir);
            ff = FFmpegSetup.Locate(appDir, settings.FFmpegPath);
            history = new History(settings.Folder);
            presets = new Presets(settings.Folder);

            using (var s = Resource("logo.png"))
            {
                var bmp = new BitmapImage();
                bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.StreamSource = s; bmp.EndInit();
                E<Image>("Logo").Source = bmp;
                Window.Icon = bmp;
            }

            Strings.Language = Strings.Valid((settings.Language ?? Strings.Detect(CultureInfo.CurrentUICulture.Name)));
            var languageBox = E<ComboBox>("LangBox");
            foreach (var l in Strings.Languages) languageBox.Items.Add(new ComboBoxItem { Content = l[1], Tag = l[0] });
            for (int i = 0; i < languageBox.Items.Count; i++)
                if ((string)((ComboBoxItem)languageBox.Items[i]).Tag == Strings.Language) languageBox.SelectedIndex = i;
            RestoreOptions();
            ApplyTheme();
            Wire();
            WireTheme();
            ApplyLanguage();
            string first = launch.Tool ?? settings.Tool;
            SelectTool(Array.IndexOf(Tools, first) >= 0 ? first : "Compress");
            pending = launch.Files.ToArray();
            Status("st_ready");

            Window.ContentRendered += (s, e) =>
            {
                RefreshFFmpeg();
                Updater.Confirm(ExePath);
                CheckForUpdate();
                if (!ff.Found) DownloadFFmpeg();
                else LoadPending();
                StartShellMenu();
            };
        }

        static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
        T E<T>(string name) where T : class { return (T)(object)Window.FindName(name); }
        bool On(string name) { return E<ToggleButton>(name).IsChecked == true; }
        string Txt(string name) { return E<TextBox>(name).Text.Trim(); }
        static string T_(string key, params object[] a) { return Strings.Get(key, a); }


        void Wire()
        {
            foreach (var t in Tools)
            {
                string name = t;
                E<RadioButton>("Nav" + t).Checked += (s, e) => SelectTool(name);
            }
            E<ComboBox>("LangBox").SelectionChanged += (s, e) =>
            {
                var item = E<ComboBox>("LangBox").SelectedItem as ComboBoxItem;
                if (item == null || (string)item.Tag == Strings.Language) return;
                Strings.Language = (string)item.Tag;
                ApplyLanguage();
                RefreshShellMenu();
            };

            Click("InBrowse", () => { var f = PickFiles(false); if (f.Length > 0) Load(f[0]); });
            E<TextBox>("InPath").KeyDown += (s, e) => { if (e.Key == Key.Return) Load(Txt("InPath")); };
            Click("OutBrowse", PickOutput);
            Click("Go", Start);
            Click("Stop", () => { if (running != null) running.Cancel(); });
            Click("Reveal", () => { if (File.Exists(lastOutput)) Process.Start("explorer.exe", "/select,\"" + lastOutput + "\""); });
            Click("FfDownload", () => DownloadFFmpeg());
            Click("ShowLog", Log.Open);
            Click("OpenStudio", OpenStudio);
            Click("UpdateButton", ApplyUpdate);

            E<TextBox>("CmSize").TextChanged += (s, e) => { Estimate(); };
            foreach (var n in new[] { "CmMB", "CmGB", "CmH264", "CmHevc", "CmAv1", "CmScale" })
                E<ToggleButton>(n).Click += (s, e) => Estimate();

            foreach (var z in new[] { "100", "118", "135", "155" })
            {
                string v = z.Insert(1, ".");
                E<RadioButton>("VtZ" + z).Checked += (s, e) => E<TextBox>("VtZoom").Text = v;
            }
            Click("VtPreview", Preview);

            foreach (var n in new[] { "TrFast", "TrPrecise", "CvRemux", "CvReencode" }) E<RadioButton>(n).Checked += (s, e) => { Toggles(); SuggestOutput(); };
            foreach (var n in new[] { "CvMp4", "CvMkv", "CvMov", "AuMp3", "AuM4a", "AuWav", "AuFlac", "AuOpus", "AuAac", "CmMp4", "CmMkv", "MgMp4", "MgMkv" })
                E<RadioButton>(n).Checked += (s, e) => SuggestOutput();
            Toggles();
            WireExtras();
            WireCrop();
            WireEncoderBox();
            WireSettings();
            foreach (var n in new[] { "CrMp4", "CrMkv" }) E<RadioButton>(n).Checked += (s, e) => SuggestOutput();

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
                if (tool == "Merge") AddToMerge(files);
                else if (files.Length > 1 || Directory.Exists(files[0])) AddBatch(files);
                else Load(files[0]);
            };
            Window.Closing += (s, e) =>
            {
                if (running != null)
                {
                    if (!Ask(T_("ask_quit"))) { e.Cancel = true; return; }
                    var job = running;
                    job.Cancel();
                    if (worker != null) try { worker.Wait(4000); } catch (AggregateException) { }
                }
                if (studio != null)
                {
                    if (studio.Exporting && !Ask(T_("ask_quit"))) { e.Cancel = true; return; }
                    studio.Dispose();
                }
                SaveOptions();
            };
            Window.Closed += (s, e) => CloseThumbnails();
        }

        void Click(string name, Action a) { E<Button>(name).Click += (s, e) => a(); }

        static readonly string[] Remembered = { "CmSize", "CmMB", "CmGB", "CmH264", "CmHevc", "CmAv1", "CmScale",
            "VtZoom", "VtX", "VtY", "VtBlur", "VtBlurBg", "VtBlackBg", "VtH264", "VtHevc", "VtQHigh", "VtQMid", "VtQLow",
            "GfW320", "GfW480", "GfW720", "GfF10", "GfF15", "GfF24", "AuMp3", "AuM4a", "AuWav", "AuFlac", "AuOpus", "AuAac",
            "CmMp4", "CmMkv", "MgH264", "MgHevc", "MgQHigh", "MgQMid", "MgQLow", "MgMp4", "MgMkv",
            "CrH264", "CrHevc", "CrQHigh", "CrQMid", "CrQLow", "CrMp4", "CrMkv" };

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
            settings.Language = Strings.Language;
            settings.Tool = tool;
            settings.Save();
        }

        void ApplyLanguage()
        {
            foreach (var k in Strings.Keys) Window.Resources[k] = Strings.Get(k);
            E<TextBlock>("Heading").Text = T_("nav_" + tool.ToLowerInvariant());
            E<TextBlock>("VersionLabel").Text = "ClipKnife " + BuildInfo.Version;
            if (update != null) E<Button>("UpdateButton").Content = T_("upd_button", update.Version);
            ShowInfo();
            Estimate();
            FillEncoderBox();
            FillThemeBox();
            FillPlatformBox();
            ShowFFmpegState();
            ApplyTips(Window);
            ShowQueueCount();
            ShowShellButton();
            ShowThumbnailHint();
            DrawCrop();
            Status("st_ready");
        }

        static readonly string[] PresetTools = { "Compress", "Vertical", "Gif", "Audio", "Convert", "Adjust" };

        void SelectTool(string name)
        {
            tool = name;
            E<RadioButton>("Nav" + name).IsChecked = true;
            foreach (var t in Tools) E<Border>("Page" + t).Visibility = t == name ? Visibility.Visible : Visibility.Collapsed;
            E<TextBlock>("Heading").Text = T_("nav_" + name.ToLowerInvariant());
            E<Border>("SourceCard").Visibility = name == "Merge" ? Visibility.Collapsed : Visibility.Visible;
            E<ScrollViewer>("Pages").ScrollToTop();
            var own = name == "Captions" ? Visibility.Collapsed : Visibility.Visible;
            E<StackPanel>("OutArea").Visibility = own;
            E<Button>("Go").Visibility = own;
            E<Button>("Enqueue").Visibility = own;
            E<Border>("PresetBar").Visibility = own == Visibility.Visible && Array.IndexOf(PresetTools, name) >= 0 ? Visibility.Visible : Visibility.Collapsed;
            E<Button>("Reveal").Visibility = Visibility.Collapsed;
            ListPresets(null);
            UpdateThumbnails();
            SuggestOutput();
            ShowCrop();
        }

        void Toggles()
        {
            E<StackPanel>("TrEncode").Visibility = On("TrPrecise") ? Visibility.Visible : Visibility.Collapsed;
            E<StackPanel>("CvEncode").Visibility = On("CvReencode") ? Visibility.Visible : Visibility.Collapsed;
        }


        void ShowFFmpegState()
        {
            if (ff == null) return;
            E<TextBlock>("FfState").Text = T_(ff.Found ? "st_ff_ok" : "st_ff_missing");
            var dot = E<System.Windows.Shapes.Ellipse>("StatusDot");
            dot.Fill = new SolidColorBrush(ff.Found ? Color.FromRgb(0x6B, 0x6C, 0x75) : Color.FromRgb(0xEF, 0x44, 0x44));
            E<Button>("FfDownload").Visibility = ff.Found ? Visibility.Collapsed : Visibility.Visible;
            var label = E<TextBlock>("GpuState");
            if (!ff.Found) { label.Text = ""; return; }
            if (gpu.Count < 3) { label.Text = T_("gpu_checking"); return; }
            string summary = encoders.Summary();
            label.Text = summary.Length > 0 ? T_("gpu_ok", summary) : T_("gpu_none");
            dot.Fill = new SolidColorBrush(summary.Length > 0 ? Color.FromRgb(0x4A, 0xDE, 0x80) : Color.FromRgb(0xF5, 0xB3, 0x42));
        }

        void RefreshFFmpeg()
        {
            ff = FFmpegSetup.Locate(appDir, settings.FFmpegPath);
            gpu.Clear();
            ShowFFmpegState();
            if (!ff.Found) return;
            string exe = ff.FFmpeg;
            Task.Factory.StartNew(() =>
            {
                try { DetectEncoders(exe); }
                catch (Exception e)
                {
                    Log.Error("RefreshFFmpeg", e);
                    encoders.Fill(new Dictionary<Codec, Dictionary<Vendor, string>>());
                    encoders.Select("auto");
                }
                Post(() =>
                {
                    ApplyEncoders();
                    OfferDriver();
                });
            });
        }

        void DetectEncoders(string exe)
        {
            string preference = settings.Encoder;
            string key = EncoderCache.Key(exe, preference);
            Dictionary<Codec, Dictionary<Vendor, string>> cached;
            if (settings.EncoderCacheKey == key && EncoderCache.Fresh(settings.EncoderCacheStamp, DateTime.UtcNow) && EncoderCache.TryParse(settings.EncoderCacheData, out cached))
            {
                encoders.Fill(cached);
                encoders.Select(preference);
                return;
            }
            encoders.Detect(exe, preference);
            settings.SetEncoderCache(key, EncoderCache.Serialize(encoders.Matrix), DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
            settings.Save();
        }

        void ApplyEncoders()
        {
            foreach (Codec c in Enum.GetValues(typeof(Codec))) gpu[c] = encoders.Usable(c);
            E<RadioButton>("CmAv1").Visibility = gpu[Codec.Av1] ? Visibility.Visible : Visibility.Collapsed;
            if (!gpu[Codec.Av1] && On("CmAv1")) E<RadioButton>("CmHevc").IsChecked = true;
            ShowFFmpegState();
        }

        static readonly KeyValuePair<string, int>[] Platforms =
        {
            new KeyValuePair<string, int>("Discord 10 MB", 10), new KeyValuePair<string, int>("Discord 20 MB", 20),
            new KeyValuePair<string, int>("Email 25 MB", 25), new KeyValuePair<string, int>("Steam 30 MB", 30),
            new KeyValuePair<string, int>("Nitro Basic 50 MB", 50), new KeyValuePair<string, int>("WhatsApp 180 MB", 180),
            new KeyValuePair<string, int>("Nitro 500 MB", 500)
        };

        void FillPlatformBox()
        {
            var panel = E<WrapPanel>("PlatformPanel");
            panel.Children.Clear();
            foreach (var p in Platforms)
            {
                int size = p.Value;
                var button = new Button { Content = p.Key, Margin = new Thickness(0, 0, 8, 8), ToolTip = T_("tip_Platform", size) };
                button.Click += (s, e) =>
                {
                    E<RadioButton>("CmMB").IsChecked = true;
                    E<TextBox>("CmSize").Text = size.ToString();
                    E<RadioButton>("CmH264").IsChecked = true;
                    E<RadioButton>("CmMp4").IsChecked = true;
                    E<CheckBox>("CmScale").IsChecked = true;
                    Toggles();
                    Estimate();
                };
                panel.Children.Add(button);
            }
        }

        DateTime settingsClosed = DateTime.MinValue;

        void CloseSettings() { E<Popup>("SettingsPopup").IsOpen = false; }

        void WireSettings()
        {
            var popup = E<Popup>("SettingsPopup");
            popup.Closed += (s, e) => settingsClosed = DateTime.UtcNow;
            Click("SettingsButton", () =>
            {
                if ((DateTime.UtcNow - settingsClosed).TotalMilliseconds < 250) return;
                popup.IsOpen = true;
            });
            var auto = E<CheckBox>("AutoUpdateBox");
            auto.IsChecked = settings.AutoUpdate;
            auto.Click += (s, e) => { settings.AutoUpdate = auto.IsChecked == true; settings.Save(); };
            var notify = E<CheckBox>("NotifyBox");
            notify.IsChecked = settings.Notify;
            notify.Click += (s, e) => { settings.Notify = notify.IsChecked == true; settings.Save(); };
            Click("ShellUpdate", () => { CloseSettings(); InstallModernMenu(); });
        }

        bool fillingEncoders;

        void FillEncoderBox()
        {
            var box = E<ComboBox>("EncoderBox");
            fillingEncoders = true;
            box.Items.Clear();
            foreach (var p in Encoders.Preferences) box.Items.Add(T_("enc_" + p));
            string current = settings.Encoder;
            box.SelectedIndex = Math.Max(0, Array.IndexOf(Encoders.Preferences, current));
            fillingEncoders = false;
        }

        void WireEncoderBox()
        {
            E<ComboBox>("EncoderBox").SelectionChanged += (s, e) =>
            {
                int i = E<ComboBox>("EncoderBox").SelectedIndex;
                if (fillingEncoders || i < 0) return;
                settings.Encoder = Encoders.Preferences[i];
                settings.Save();
                if (!encoders.Detected) return;
                encoders.Select(Encoders.Preferences[i]);
                ApplyEncoders();
            };
        }

        const string AmdPage = "https://www.amd.com/en/support/download/drivers.html";
        const string NvidiaPage = "https://www.nvidia.com/Download/index.aspx";

        void OfferDriver()
        {
            if (gpu[Codec.H264] || gpu[Codec.Hevc] || gpu[Codec.Av1] || running != null) return;
            if (!settings.DriverPrompt) return;
            bool nvidia = File.Exists(Path.Combine(Environment.SystemDirectory, "nvEncodeAPI64.dll"));
            if (Ask(T_("drv_ask"))) Process.Start(nvidia ? NvidiaPage : AmdPage);
            else { settings.DriverPrompt = false; settings.Save(); }
        }

        bool EnsureFFmpeg()
        {
            if (ff.Found) return true;
            DownloadFFmpeg();
            return false;
        }

        void DownloadFFmpeg()
        {
            if (running != null || asking) return;
            int choice = Choose(T_("ff_consent", FFmpegSetup.DownloadMegabytes), T_("ff_install", FFmpegSetup.DownloadMegabytes), T_("ff_browse"), T_("ff_path"), T_("cancel"));
            if (choice == 1) { UseFFmpegFrom(PickFFmpegFolder()); return; }
            if (choice == 2) { var found = FFmpegSetup.LocateOnPath(); UseFFmpegFrom(found.Found ? Path.GetDirectoryName(found.FFmpeg) : null); return; }
            if (choice != 0) return;
            RunInBackground(ctx => FFmpegSetup.Download(appDir, ctx), () => { Status("ff_done"); RefreshFFmpeg(); LoadPending(); UpdateThumbnails(); });
        }


        string PickFFmpegFolder()
        {
            var d = new OpenFileDialog { Filter = "ffmpeg.exe|ffmpeg.exe", Title = "ffmpeg.exe" };
            return Modal(() => d.ShowDialog(Window) == true ? Path.GetDirectoryName(d.FileName) : null);
        }

        void UseFFmpegFrom(string folder)
        {
            if (folder == null) { Fail("ff_not_found"); return; }
            if (!FFmpegSetup.InFolder(folder).Found) { Fail("ff_bad_folder"); return; }
            settings.FFmpegPath = folder;
            settings.Save();
            RefreshFFmpeg();
            LoadPending();
        }

        string[] PickFiles(bool many)
        {
            var d = new OpenFileDialog { Multiselect = many, Filter = "Video / Audio|*.mp4;*.mkv;*.mov;*.avi;*.webm;*.m4v;*.ts;*.wmv;*.flv;*.gif;*.mp3;*.m4a;*.wav|*.*|*.*" };
            return Modal(() => d.ShowDialog(Window) == true ? d.FileNames : new string[0]);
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
            CloseThumbnails();
            UpdateThumbnails();
            ResetCrop();
            ShowCrop();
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
            box.Text = OutputFor(first);
        }

        string OutputFor(MediaInfo first)
        {
            var job = JobSpec.Empty(tool == "Captions" ? "Adjust" : tool);
            string ext = ".mp4";
            switch (tool)
            {
                case "Compress": if (On("CmMkv")) ext = ".mkv"; break;
                case "Merge": if (On("MgMkv")) ext = ".mkv"; break;
                case "Trim": if (!On("TrPrecise")) ext = Path.GetExtension(first.Path); break;
                case "Crop": if (On("CrMkv")) ext = ".mkv"; break;
                case "Gif": ext = ".gif"; break;
                case "Audio": ext = AudioJob.Extension(SelectedAudio()); break;
                case "Convert": ext = On("CvMkv") ? ".mkv" : On("CvMov") ? ".mov" : ".mp4"; break;
            }
            return Naming.Unique(first.Path, job.Suffix, ext, Queued);
        }

        static readonly string[] BatchTools = { "Compress", "Vertical", "Gif", "Audio", "Convert", "Adjust" };
        bool batchMode;

        void AddBatch(string[] dropped)
        {
            if (Array.IndexOf(BatchTools, tool) < 0)
            {
                if (dropped.Length > 1 && !Directory.Exists(dropped[0])) Load(dropped[0]);
                else { Fail("err_folder_tool"); Show(T_("err_folder_tool"), MessageBoxImage.Information); }
                return;
            }
            if (!EnsureFFmpeg()) return;
            var files = new List<string>();
            foreach (var path in dropped)
            {
                if (Directory.Exists(path)) files.AddRange(Folders.Media(path));
                else if (File.Exists(path)) files.Add(path);
            }
            if (files.Count == 0) { Fail("err_folder_empty"); return; }
            var before = source;
            int added = 0, skipped = 0;
            batchMode = true;
            try
            {
                foreach (var path in files)
                {
                    try
                    {
                        var info = JobSpec.Probe(ff, path);
                        if (tool == "Audio" ? !info.HasAudio : !info.HasVideo) { skipped++; continue; }
                        source = info;
                        var job = BuildJob();
                        if (job == null || !CodecSupported(job)) { skipped++; continue; }
                        job.Output = OutputFor(info);
                        queue.Add(job);
                        added++;
                    }
                    catch (UserError ex) { Log.Warn("Batch skipped " + path + ": " + ex.Message); skipped++; }
                }
            }
            finally
            {
                source = before;
                batchMode = false;
            }
            ShowQueueCount();
            SuggestOutput();
            SaveOptions();
            Status("queue_folder_added", added, skipped);
        }

        AudioFormat SelectedAudio()
        {
            foreach (AudioFormat f in Enum.GetValues(typeof(AudioFormat)))
                if (On("Au" + f)) return f;
            return AudioFormat.Mp3;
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
            if (Modal(() => d.ShowDialog(Window) == true)) E<TextBox>("OutPath").Text = d.FileName;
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

        double Optional(string name) { return Txt(name).Length == 0 ? 0 : Number(name); }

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

        Job BuildJob()
        {
            if (tool == "Merge")
            {
                if (merge.Count < 2) throw new UserError("err_merge_count");
                return new MergeJob { Sources = new List<MediaInfo>(merge), Codec = CodecOf("Mg"), Qp = Qp("Mg"), Container = On("MgMkv") ? Container.Mkv : Container.Mp4 };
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
                    if (max >= source.Bytes && !batchMode && !Ask(T_("ask_smaller"))) return null;
                    return new CompressJob { Source = source, MaxBytes = max, Codec = codec, AutoScale = On("CmScale"), Container = On("CmMkv") ? Container.Mkv : Container.Mp4 };
                case "Vertical": return Vertical();
                case "Crop": return Crop();
                case "Trim": return new TrimJob { Source = source, Start = Time("TrStart"), End = Time("TrEnd"), Precise = On("TrPrecise"), Codec = CodecOf("Tr"), Qp = Qp("Tr") };
                case "Gif": return new GifJob { Source = source, Start = Time("GfStart"), Length = Number("GfLength"),
                    Width = On("GfW320") ? 320 : On("GfW720") ? 720 : 480, Fps = On("GfF10") ? 10 : On("GfF24") ? 24 : 15 };
                case "Audio": return new AudioJob { Source = source, Normalize = On("AuNorm"), Denoise = On("AuDenoise"), Format = SelectedAudio() };
                case "Convert": return new ConvertJob { Source = source, Remux = On("CvRemux"), Codec = CodecOf("Cv"), Qp = Qp("Cv"),
                    Extension = On("CvMkv") ? ".mkv" : On("CvMov") ? ".mov" : ".mp4",
                    MaxShortSide = On("CvR1080") ? 1080 : On("CvR720") ? 720 : On("CvR480") ? 480 : 0,
                    MaxFps = On("CvF60") ? 60 : On("CvF30") ? 30 : 0 };
                default: return new AdjustJob { Source = source, Speed = Number("AdSpeed"), Mirror = On("AdMirror"), Mute = On("AdMute"), Normalize = On("AdNorm"), Denoise = On("AdDenoise"), RemoveSilence = On("AdSilence"),
                    Rotate = On("AdRotR") ? Turn.Right : On("AdRotL") ? Turn.Left : On("AdRot180") ? Turn.Half : Turn.None,
                    FadeIn = Optional("AdFadeIn"), FadeOut = Optional("AdFadeOut"), Codec = CodecOf("Ad"), Qp = Qp("Ad") };
            }
        }

        bool CodecSupported(Job job)
        {
            Codec? c = job.EncodingCodec;
            return c == null || !gpu.ContainsKey(c.Value) || gpu[c.Value];
        }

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
                    studio.InstalledFonts = () => System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(System.Windows.Media.Fonts.SystemFontFamilies, f => f.Source));
                    studioVideo = source.Path;
                }
                studio.Language = Strings.Language;
                studio.Theme = settings.Theme;
                var box = E<TextBox>("StudioUrl");
                box.Text = studio.Url;
                box.Visibility = Visibility.Visible;
                OpenAppWindow(studio.Url);
            }
            catch (Exception ex) { Fail("err_generic"); Show(ex.Message, MessageBoxImage.Error); }
        }

        string studioVideo;

        static void OpenAppWindow(string url)
        {
            var edge = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe", "", null) as string;
            if (edge != null && File.Exists(edge)) Process.Start(edge, "--app=" + url + " --start-maximized");
            else Process.Start(url);
        }


        const double ShellDialogHeight = 320, ShellDialogHeightWindows11 = 480;
        // Typing in the crop boxes redraws a full frame, so wait for the user to pause; the trim preview needs a shorter pause while scrubbing.
        const int CropDebounceMs = 250, TrimPreviewDebounceMs = 70, TrimSettleMs = 350, TrimSeekThrottleMs = 120, TrimSeekSettleMs = 500, TrimClockMs = 40, IdleRetrySeconds = 3;
        // A frame requested exactly at the end of a file often does not exist, so previews stay slightly before it.
        const int TrimProxyHeight = 480, RemoveAttempts = 5, RemoveWaitMs = 300;
        const double SnapshotEndFactor = 0.98;

        static string ExePath { get { return Assembly.GetExecutingAssembly().Location; } }

        void CheckForUpdate()
        {
            if (!settings.AutoUpdate) return;
            Task.Factory.StartNew(() =>
            {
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
                catch (Exception logged) { Log.Error("MainView#3", logged); }
            });
        }

        void OfferUpdate()
        {
            if (settings.SkippedUpdate == update.Version.ToString()) return;
            WhenIdle(ApplyUpdate);
        }

        void WhenIdle(Action action)
        {
            if (running != null || asking || (studio != null && studio.Exporting))
            {
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(IdleRetrySeconds) };
                timer.Tick += (s, e) => { timer.Stop(); WhenIdle(action); };
                timer.Start();
                return;
            }
            action();
        }

        void ApplyUpdate()
        {
            if (running != null || update == null || (studio != null && studio.Exporting)) return;
            if (!Ask(T_("upd_ask", update.Version, BuildInfo.Version)))
            {
                settings.SkippedUpdate = update.Version.ToString();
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


        Task worker;
        string prefix = "";

        Job Prepare()
        {
            var job = BuildJob();
            if (job == null) return null;
            if (!CodecSupported(job)) throw new UserError("err_encoder");
            string output = Txt("OutPath").Trim('"');
            if (output.Length == 0) throw new UserError("err_no_output");
            string ext = job.ForcedExtension;
            if (ext != null && !output.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) output += ext;
            else if (!Path.HasExtension(output)) output += job.SuggestedExtension;
            output = Path.GetFullPath(output);
            if ((File.Exists(output) || Queued(output)) && !Ask(T_("ask_overwrite", output))) return null;
            E<TextBox>("OutPath").Text = output;
            job.Output = output;
            SaveOptions();
            return job;
        }

        void Start()
        {
            if (running != null || !EnsureFFmpeg()) return;
            Guard(() =>
            {
                var job = Prepare();
                if (job != null) RunJob(job, false, null, null);
            });
        }

        void Guard(Action action)
        {
            try { action(); }
            catch (UserError ex) { Fail(ex.Message); }
            catch (Exception ex) { Fail("err_generic"); Show(ex.Message, MessageBoxImage.Error); }
        }

        void RunJob(Job job, bool quiet, Action succeeded, Action<bool> failed)
        {
            job.FFmpeg = ff.FFmpeg;
            job.Enc = encoders;
            var spec = job.ToSpec();
            var clock = Stopwatch.StartNew();
            JobResult result = null;
            RunInBackground(ctx => result = job.Execute(ctx), () =>
            {
                history.Add(spec, result.Bytes, clock.Elapsed.TotalSeconds, true, null);
                lastOutput = job.Output;
                string size = Fmt.Size(result.Bytes);
                if (result.ScaledHeight > 0) size += " (" + T_("st_scaled", result.ScaledHeight) + ")";
                Status("st_done", size, job.Output);
                E<ProgressBar>("Bar").Value = 100;
                E<Button>("Reveal").Visibility = Visibility.Visible;
                if (!quiet) Notifier.Finished(Window, settings.Notify, true);
                if (succeeded != null) succeeded();
            }, (error, cancelled) =>
            {
                history.Add(spec, 0, clock.Elapsed.TotalSeconds, false, cancelled ? T_("st_cancelled") : Describe(error));
                if (failed != null) failed(cancelled);
            }, quiet);
        }

        static string Describe(Exception error)
        {
            var known = error as UserError;
            string text = known != null ? T_(known.Message) : T_("err_generic");
            string detail = known != null ? known.Detail : error.Message;
            Log.Warn("Job failed: " + detail);
            detail = ErrorReport.Summary(detail);
            string hint = ErrorReport.Hint(detail);
            if (hint != null) text += "\n\n" + T_(hint);
            return detail.Length > 0 ? text + "\n\n" + detail : text;
        }

        void Preview()
        {
            if (running != null || !EnsureFFmpeg()) return;
            if (source == null || !source.HasVideo) { Fail("err_no_file"); return; }
            try
            {
                var job = Vertical();
                job.FFmpeg = ff.FFmpeg;
                double at = source.Duration * E<Slider>("VtPos").Value / 100 * SnapshotEndFactor;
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

        void RunInBackground(Action<JobContext> work, Action done, Action<Exception, bool> failed = null, bool quiet = false)
        {
            var ctx = new JobContext();
            ctx.Progress = (pct, label) =>
            {
                string left = ctx.TimeLeft;
                Post(() =>
                {
                    if (running != ctx) return;
                    var parts = label.Split('|');
                    string text = prefix + (parts.Length > 1 ? T_(parts[0], parts[1]) : T_(parts[0]));
                    text += " · " + (int)pct + "%";
                    if (left != null) text += " · " + T_("eta_left", left);
                    E<ProgressBar>("Bar").Value = pct;
                    Status("{0}", text);
                });
            };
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
                    if (error == null) { done(); return; }
                    bool cancelled = ctx.Cancelled;
                    var known = error as UserError;
                    if (cancelled) Status("st_cancelled");
                    else Fail(known != null ? known.Message : "err_generic");
                    if (failed != null) failed(error, cancelled);
                    if (!cancelled && !quiet) ShowError(error);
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
            E<Button>("Enqueue").IsEnabled = !busy;
            E<Button>("ShellButton").IsEnabled = !busy;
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
            return Message(text, true, false);
        }

        void Show(string text, MessageBoxImage icon)
        {
            Message(text, false, icon == MessageBoxImage.Error);
        }

        T Modal<T>(Func<T> show)
        {
            bool before = asking;
            asking = true;
            try { return show(); }
            finally { asking = before; }
        }
    }
}
