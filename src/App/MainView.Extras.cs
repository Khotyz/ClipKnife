using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClipKnife.Core;

namespace ClipKnife.App
{
    public partial class MainView
    {
        Presets presets;
        bool listingPresets;
        string[] pending = new string[0];
        string thumbSource;
        volatile int thumbGeneration;
        Task thumbTask;
        readonly List<string> thumbFolders = new List<string>();

        void WireExtras()
        {
            Click("DetailsButton", ShowDetails);
            Click("HistoryButton", ShowHistory);
            Click("QueueButton", ShowQueue);
            Click("Enqueue", AddToQueue);
            Click("ShellButton", ToggleShellMenu);
            Click("PreSave", SavePreset);
            Click("PreDelete", DeletePreset);
            E<ComboBox>("PreList").SelectionChanged += (s, e) =>
            {
                var name = E<ComboBox>("PreList").SelectedItem as string;
                if (!listingPresets && name != null) ApplyPreset(name);
                E<Button>("PreDelete").IsEnabled = name != null;
            };
            Window.PreviewKeyDown += Shortcut;
        }

        void LoadPending()
        {
            var files = pending;
            pending = new string[0];
            if (files.Length == 0) return;
            if (tool == "Merge") AddToMerge(files); else Load(files[0]);
        }

        void Shortcut(object sender, KeyEventArgs e)
        {
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            bool idle = running == null;
            if (Keyboard.Modifiers == ModifierKeys.None)
            {
                if (key == Key.Escape && !idle) { running.Cancel(); e.Handled = true; }
                else if (key == Key.Return && idle && !e.IsRepeat && tool != "Captions" &&
                    !(Keyboard.FocusedElement is TextBoxBase) && !(Keyboard.FocusedElement is ComboBox) && !(Keyboard.FocusedElement is ComboBoxItem))
                {
                    e.Handled = true;
                    Start();
                }
                return;
            }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            int index = key >= Key.D1 && key <= Key.D9 ? key - Key.D1 : key >= Key.NumPad1 && key <= Key.NumPad9 ? key - Key.NumPad1 : -1;
            if (index >= 0 && index < Tools.Length) { if (idle) SelectTool(Tools[index]); }
            else if (key == Key.O)
            {
                if (!idle) return;
                var files = PickFiles(tool == "Merge");
                if (files.Length > 0) { if (tool == "Merge") AddToMerge(files); else Load(files[0]); }
            }
            else if (key == Key.S) { if (idle && tool != "Captions") PickOutput(); }
            else if (key == Key.H) { if (idle) ShowHistory(); }
            else if (key == Key.D) ShowDetails();
            else if (key == Key.Q) { if (idle) ShowQueue(); }
            else return;
            e.Handled = true;
        }

        void ListPresets(string select)
        {
            var list = E<ComboBox>("PreList");
            listingPresets = true;
            list.Items.Clear();
            foreach (var n in presets.Names(tool)) list.Items.Add(n);
            list.SelectedItem = select;
            listingPresets = false;
            list.IsEnabled = list.Items.Count > 0;
            E<Button>("PreDelete").IsEnabled = list.SelectedItem != null;
        }

        Dictionary<string, string> CaptureOptions()
        {
            var values = new Dictionary<string, string>();
            foreach (var n in Presets.Controls(tool))
            {
                var box = Window.FindName(n) as TextBox;
                values[n] = box != null ? box.Text.Trim() : (On(n) ? "1" : "0");
            }
            return values;
        }

        void ApplyPreset(string name)
        {
            var values = presets.Get(tool, name);
            if (values == null) return;
            foreach (var n in Presets.Controls(tool))
            {
                string v;
                if (!values.TryGetValue(n, out v)) continue;
                var box = Window.FindName(n) as TextBox;
                if (box != null) box.Text = v;
                else if (E<ToggleButton>(n) is CheckBox || v == "1") E<ToggleButton>(n).IsChecked = v == "1";
            }
            if (tool == "Vertical")
            {
                string zoom = Txt("VtZoom");
                double wanted = MediaInfo.Num(zoom, 0);
                foreach (var z in new[] { "100", "118", "135", "155" })
                    E<RadioButton>("VtZ" + z).IsChecked = Math.Abs(wanted - int.Parse(z) / 100.0) < 0.001;
                E<TextBox>("VtZoom").Text = zoom;
            }
            if (E<RadioButton>("CmAv1").Visibility != Visibility.Visible && On("CmAv1")) E<RadioButton>("CmHevc").IsChecked = true;
            Toggles();
            Estimate();
            SuggestOutput();
        }

        void SavePreset()
        {
            var current = E<ComboBox>("PreList").SelectedItem as string;
            string name = AskName(current ?? "");
            if (name == null) return;
            string existing = presets.Find(tool, name);
            if (existing != null && !Ask(T_("pre_replace_ask", existing))) return;
            if (!presets.Put(tool, name, CaptureOptions())) { Fail("err_preset_save"); return; }
            ListPresets(name);
            Status("pre_saved");
        }

        void DeletePreset()
        {
            var name = E<ComboBox>("PreList").SelectedItem as string;
            if (name == null || !Ask(T_("pre_delete_ask", name))) return;
            if (!presets.Delete(tool, name)) { Fail("err_preset_save"); return; }
            ListPresets(null);
            Status("pre_deleted");
        }

        void ShowThumbnailHint()
        {
            E<TextBlock>("TrThumbHint").Text = T_("thumb_hint");
        }

        void UpdateThumbnails()
        {
            if (tool != "Trim" || source == null || !source.HasVideo || ff == null || !ff.Found || thumbSource == source.Path) return;
            CloseThumbnails();
            thumbSource = source.Path;
            string folder = Path.Combine(Path.GetTempPath(), "clipknife_thumbs_" + Guid.NewGuid().ToString("N"));
            try { Directory.CreateDirectory(folder); }
            catch (Exception) { return; }
            thumbFolders.Add(folder);
            var times = Thumbnails.Times(source.Duration);
            var images = new Image[times.Length];
            var grid = E<UniformGrid>("TrThumbs");
            for (int i = 0; i < times.Length; i++)
            {
                double at = times[i];
                images[i] = new Image { Height = 72, Stretch = Stretch.Uniform };
                var panel = new StackPanel();
                panel.Children.Add(new Border { Background = Brushes.Black, CornerRadius = new CornerRadius(4), Child = images[i] });
                panel.Children.Add(new TextBlock { Text = Fmt.Time(at), FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) });
                var cell = new Border { Child = panel, Margin = new Thickness(0, 0, 6, 6), Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = T_("thumb_loading") };
                cell.MouseLeftButtonUp += (s, e) => E<TextBox>("TrStart").Text = Fmt.N(at);
                cell.MouseRightButtonUp += (s, e) => E<TextBox>("TrEnd").Text = Fmt.N(at);
                grid.Children.Add(cell);
            }
            E<StackPanel>("TrStrip").Visibility = Visibility.Visible;
            ShowThumbnailHint();

            int generation = thumbGeneration;
            string exe = ff.FFmpeg, input = source.Path;
            thumbTask = Task.Factory.StartNew(() =>
            {
                for (int i = 0; i < times.Length && generation == thumbGeneration; i++)
                {
                    int index = i;
                    string png = Path.Combine(folder, index + ".png");
                    try { if (!Thumbnails.Render(exe, input, times[index], png)) continue; }
                    catch (Exception) { continue; }
                    Post(() =>
                    {
                        if (generation != thumbGeneration) return;
                        try
                        {
                            var bmp = new BitmapImage();
                            bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.UriSource = new Uri(png); bmp.EndInit();
                            images[index].Source = bmp;
                            ((FrameworkElement)grid.Children[index]).ToolTip = null;
                        }
                        catch (Exception) { }
                    });
                }
                if (generation != thumbGeneration) Remove(folder);
            }, TaskCreationOptions.LongRunning);
        }

        void CloseThumbnails()
        {
            thumbGeneration++;
            thumbSource = null;
            E<UniformGrid>("TrThumbs").Children.Clear();
            E<StackPanel>("TrStrip").Visibility = Visibility.Collapsed;
            if (thumbTask != null)
                try { thumbTask.Wait(Window.IsVisible ? 0 : 5000); }
                catch (AggregateException) { }
            foreach (var folder in thumbFolders) Remove(folder);
            thumbFolders.RemoveAll(f => !Directory.Exists(f));
        }

        static void Remove(string folder)
        {
            try { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
            catch (Exception) { }
        }

        void ShowShellButton()
        {
            E<Button>("ShellButton").Content = T_(settings.Get("shell_menu", "0") == "1" ? "shell_unregister" : "shell_register");
        }

        void StartShellMenu()
        {
            string state = settings.Get("shell_menu", null);
            if (state == "1") RefreshShellMenu();
            else if (state == null) WhenIdle(() => { if (settings.Get("shell_menu", null) == null) OfferShellMenu(); });
        }

        void OfferShellMenu()
        {
            if (Ask(T_("shell_ask"))) SetShellMenu(true);
            else RememberShellMenu(false);
        }

        void ToggleShellMenu()
        {
            if (settings.Get("shell_menu", "0") == "1") SetShellMenu(false);
            else OfferShellMenu();
        }

        void SetShellMenu(bool register)
        {
            try
            {
                if (register) ExplorerMenu.Register(ExePath);
                else ExplorerMenu.Unregister();
                RememberShellMenu(register);
                Status(register ? "shell_added" : "shell_removed");
            }
            catch (Exception ex) { Fail("err_shell"); Show(ex.Message, MessageBoxImage.Error); }
        }

        void RememberShellMenu(bool registered)
        {
            settings.Set("shell_menu", registered ? "1" : "0");
            settings.Save();
            ShowShellButton();
        }

        void RefreshShellMenu()
        {
            if (settings.Get("shell_menu", "0") != "1") return;
            try { ExplorerMenu.Register(ExePath); }
            catch (Exception) { }
        }
    }
}
