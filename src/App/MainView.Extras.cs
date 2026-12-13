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
            Click("ShellButton", () => { CloseSettings(); ShowShellDialog(); });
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
            E<Button>("ShellButton").Content = T_("shell_button");
        }

        void StartShellMenu()
        {
            Task.Factory.StartNew(() =>
            {
                bool classic = ExplorerMenu.Installed();
                var state = ShellComponent.Windows11 ? ShellComponent.State() : PackageState.Missing;
                Post(() => AdoptShellMenu(classic, state));
            });
        }

        void AdoptShellMenu(bool classic, PackageState state)
        {
            bool modern = state == PackageState.Current || state == PackageState.Outdated;
            E<Button>("ShellUpdate").Visibility = state == PackageState.Outdated && ShellComponent.Available ? Visibility.Visible : Visibility.Collapsed;
            if (classic || modern)
            {
                ExplorerMenu.Adopt(settings);
                settings.Set("shell_menu", "1");
                settings.Set("shell_win11", modern ? "1" : "0");
                settings.Save();
                RefreshShellMenu();
                return;
            }
            if (settings.Get("shell_menu", null) == null) { WhenIdle(OfferShellMenu); return; }
            if (state == PackageState.Unknown) return;
            if (settings.Get("shell_menu", "0") == "1" || settings.Get("shell_win11", "0") == "1")
            {
                settings.Set("shell_menu", "0");
                settings.Set("shell_win11", "0");
                settings.Save();
            }
        }

        void OfferShellMenu()
        {
            bool yes = Ask(T_("shell_ask"));
            RememberShellMenu(yes);
            if (yes) OfferModernMenu();
        }

        void OfferModernMenu()
        {
            if (!ShellComponent.Available || settings.Get("shell_win11", null) != null || settings.Get("shell_menu", "0") != "1") return;
            if (Ask(T_("shell_win11_ask"))) InstallModernMenu();
            else RememberModernMenu(false);
        }

        void InstallModernMenu()
        {
            if (running != null) return;
            string exe = ExePath;
            RunInBackground(ctx => ShellComponent.Install(exe, ctx), () =>
            {
                E<Button>("ShellUpdate").Visibility = Visibility.Collapsed;
                RememberModernMenu(true);
                Status("shell_win11_added");
            }, (error, cancelled) => Task.Factory.StartNew(() =>
            {
                var state = ShellComponent.State();
                Post(() => RememberModernMenu(state == PackageState.Current || state == PackageState.Outdated));
            }));
            Status("shell_working");
        }

        void RemoveModernMenu()
        {
            if (running != null) return;
            RunInBackground(ctx => ShellComponent.Remove(ctx), () =>
            {
                RememberModernMenu(false);
                Status("shell_win11_removed");
            });
            Status("shell_working");
        }

        void RememberShellMenu(bool on)
        {
            settings.Set("shell_menu", on ? "1" : "0");
            settings.Save();
            if (RefreshShellMenu()) Status(on ? "shell_added" : "shell_removed");
        }

        void RememberModernMenu(bool on)
        {
            settings.Set("shell_win11", on ? "1" : "0");
            settings.Save();
            RefreshShellMenu();
        }

        bool RefreshShellMenu()
        {
            if (settings.Get("shell_menu", null) == null && settings.Get("shell_win11", null) == null) return true;
            try
            {
                ExplorerMenu.Apply(settings, ExePath);
                return true;
            }
            catch (Exception ex)
            {
                Fail("err_shell");
                Show(ex.Message, MessageBoxImage.Error);
                return false;
            }
        }

        void ShowShellDialog()
        {
            if (running != null) return;
            bool on = settings.Get("shell_menu", "0") == "1";
            bool modern = settings.Get("shell_win11", "0") == "1";
            var d = Dialog(T_("shell_title"), 600, ShellComponent.Windows11 ? 480 : 320);
            var body = new StackPanel();
            body.Children.Add(Line(T_("shell_choose"), false, new Thickness(0, 0, 0, 10)));
            var boxes = new CheckBox[ShellVerbs.All.Length];
            for (int i = 0; i < boxes.Length; i++)
            {
                var verb = ShellVerbs.All[i];
                boxes[i] = new CheckBox { Content = T_(verb.Label), IsChecked = settings.Get("shell_" + verb.Tool, "1") == "1" };
                body.Children.Add(boxes[i]);
            }
            Action next = null;
            if (ShellComponent.Windows11)
            {
                body.Children.Add(Line(T_(modern ? "shell_win11_on" : "shell_win11_off"), false, new Thickness(0, 18, 0, 6)));
                body.Children.Add(Line(T_(ShellComponent.Included || modern ? "shell_win11_info" : "shell_win11_missing"), true, new Thickness(0, 0, 0, 10)));
                if (ShellComponent.Included || modern)
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-8, 0, 0, 0) };
                    Action_(row, T_(modern ? "shell_win11_remove" : "shell_win11_add"), () =>
                    {
                        if (modern) next = () => { SaveShellChoices(boxes, on); RemoveModernMenu(); };
                        else next = () =>
                        {
                            if (!Array.Exists(boxes, b => b.IsChecked == true))
                                foreach (var b in boxes) b.IsChecked = true;
                            SaveShellChoices(boxes, true);
                            InstallModernMenu();
                        };
                        d.Close();
                    });
                    body.Children.Add(row);
                }
            }
            StackPanel buttons;
            Frame(d, new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, out buttons);
            var removeAll = Action_(buttons, T_("shell_remove_all"), () =>
            {
                next = () =>
                {
                    RememberShellMenu(false);
                    if (modern) RemoveModernMenu();
                };
                d.Close();
            });
            removeAll.IsEnabled = on || modern;
            var save = Action_(buttons, T_("shell_save"), () =>
            {
                next = () => SaveShellChoices(boxes, Array.Exists(boxes, b => b.IsChecked == true));
                d.Close();
            });
            save.IsDefault = true;
            Action_(buttons, T_("close"), d.Close);
            Open(d);
            if (next != null) next();
        }

        void SaveShellChoices(CheckBox[] boxes, bool on)
        {
            for (int i = 0; i < boxes.Length; i++) settings.Set("shell_" + ShellVerbs.All[i].Tool, boxes[i].IsChecked == true ? "1" : "0");
            RememberShellMenu(on);
        }
    }
}
