using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClipKnife.Core;

namespace ClipKnife.App
{
    public partial class MainView
    {
        const double DetailsDialogHeight = 430, HistoryDialogHeight = 560, QueueDialogHeight = 440, MessageDialogHeight = 200, NameDialogHeight = 180;
        History history;
        readonly List<Job> queue = new List<Job>();

        Window Dialog(string title, double width, double height)
        {
            var d = new Window
            {
                Owner = Window, Title = title, Width = width, Height = height, Icon = Window.Icon,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
                FontFamily = Window.FontFamily, FontSize = Window.FontSize, UseLayoutRounding = true
            };
            d.Resources.MergedDictionaries.Add(Window.Resources);
            d.SetResourceReference(Control.BackgroundProperty, "Bg");
            d.SetResourceReference(Control.ForegroundProperty, "Text");
            TitleBar.Apply(d);
            d.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) { e.Handled = true; d.Close(); } };
            return d;
        }

        void Open(Window dialog) { Modal(() => dialog.ShowDialog()); }

        static Button Action_(Panel panel, string text, Action click)
        {
            var b = new Button { Content = text, Margin = new Thickness(8, 0, 0, 0) };
            b.Click += (s, e) => click();
            panel.Children.Add(b);
            return b;
        }

        static DockPanel Frame(Window dialog, UIElement body, out StackPanel buttons)
        {
            var root = new DockPanel { Margin = new Thickness(18) };
            buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            DockPanel.SetDock(buttons, Dock.Bottom);
            root.Children.Add(buttons);
            root.Children.Add(body);
            dialog.Content = root;
            return root;
        }

        static TextBlock Line(string text, bool faded, Thickness margin)
        {
            var t = new TextBlock { Text = text, Margin = margin, TextWrapping = TextWrapping.Wrap };
            if (faded) { t.FontSize = 12; t.SetResourceReference(TextBlock.ForegroundProperty, "Sub"); }
            return t;
        }

        static void Cell(Grid grid, int row, int column, string text, bool faded)
        {
            while (grid.RowDefinitions.Count <= row) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            while (grid.ColumnDefinitions.Count <= column) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = Line(text.Length == 0 ? "—" : text, faded, new Thickness(0, 0, 18, 8));
            t.TextWrapping = TextWrapping.NoWrap;
            Grid.SetRow(t, row);
            Grid.SetColumn(t, column);
            grid.Children.Add(t);
        }

        static string Rate(long bits)
        {
            if (bits <= 0) return "";
            return bits >= 1000000 ? (bits / 1000000.0).ToString("0.00", CultureInfo.CurrentCulture) + " Mbps" : (bits / 1000) + " kbps";
        }

        void ShowDetails()
        {
            var info = source;
            if (tool == "Merge")
            {
                int i = E<ListBox>("MgList").SelectedIndex;
                info = merge.Count > 0 ? merge[i >= 0 ? i : 0] : null;
            }
            if (info == null) { Fail("err_no_file"); return; }

            var body = new StackPanel();
            body.Children.Add(Line(Path.GetFileName(info.Path), false, new Thickness(0, 0, 0, 12)));
            var summary = new Grid();
            string[,] rows = {
                { T_("det_container"), info.Container }, { T_("det_duration"), Fmt.Time(info.Duration) },
                { T_("det_bitrate"), Rate(info.BitRate) }, { T_("det_size"), Fmt.Size(info.Bytes) } };
            for (int r = 0; r < rows.GetLength(0); r++) { Cell(summary, r, 0, rows[r, 0], true); Cell(summary, r, 1, rows[r, 1], false); }
            body.Children.Add(summary);

            var table = new Grid { Margin = new Thickness(0, 16, 0, 0) };
            var head = new[] { "col_type", "col_codec", "col_profile", "col_dims", "col_fps", "col_bitrate", "col_rate", "col_channels", "col_lang" };
            for (int c = 0; c < head.Length; c++) Cell(table, 0, c, T_(head[c]), true);
            for (int n = 0; n < info.Streams.Count; n++)
            {
                var s = info.Streams[n];
                string type = s.CoverArt ? T_("type_cover") : s.Type == "video" ? T_("type_video") : s.Type == "audio" ? T_("type_audio") : s.Type == "subtitle" ? T_("type_subtitle") : s.Type;
                var values = new[] { type, s.Codec, s.Profile, s.Width > 0 ? s.Width + "×" + s.Height : "", s.Fps > 0 ? s.Fps.ToString("0.##") : "",
                    Rate(s.BitRate), s.SampleRate > 0 ? s.SampleRate + " Hz" : "", s.Channels > 0 ? s.Channels.ToString() : "", s.Language };
                for (int c = 0; c < values.Length; c++) Cell(table, n + 1, c, values[c], false);
            }
            body.Children.Add(table);

            var d = Dialog(T_("det_title"), 880, DetailsDialogHeight);
            StackPanel buttons;
            Frame(d, new ScrollViewer { Content = body, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, out buttons);
            Action_(buttons, T_("close"), d.Close);
            Open(d);
        }

        void ShowHistory()
        {
            if (running != null) return;
            history.Reload();
            var d = Dialog(T_("hist_title"), 720, HistoryDialogHeight);
            var list = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            HistoryEntry redo = null;
            if (history.Entries.Count == 0) list.Children.Add(Line(T_("hist_empty"), true, new Thickness(0)));
            foreach (var item in history.Entries)
            {
                var entry = item;
                var card = new StackPanel();
                card.Children.Add(Line(T_("nav_" + entry.Tool.ToLowerInvariant()) + "  ·  " + entry.Timestamp + "  ·  " + T_(entry.Success ? "hist_ok" : "hist_failed"), false, new Thickness(0)));
                var names = new List<string>();
                foreach (var input in entry.Inputs) names.Add(Path.GetFileName(input));
                card.Children.Add(Line(string.Join(", ", names.ToArray()) + "  →  " + Path.GetFileName(entry.Output), true, new Thickness(0, 4, 0, 0)));
                string facts = T_("hist_took", EtaEstimator.Short(entry.Duration));
                if (entry.Success) facts = Fmt.Size(entry.Size) + "  ·  " + facts;
                card.Children.Add(Line(facts, true, new Thickness(0, 2, 0, 0)));
                if (!entry.Success)
                {
                    var error = Line((entry.Error ?? "").Split('\n')[0], true, new Thickness(0, 2, 0, 0));
                    error.ToolTip = entry.Error;
                    card.Children.Add(error);
                }
                var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0) };
                Action_(actions, T_("hist_redo"), () => { redo = entry; d.Close(); });
                Action_(actions, T_("show"), () => Reveal(entry.Output));
                card.Children.Add(actions);
                var border = new Border { Child = card };
                border.SetResourceReference(FrameworkElement.StyleProperty, "Card");
                list.Children.Add(border);
            }
            StackPanel buttons;
            Frame(d, new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, out buttons);
            var clear = Action_(buttons, T_("hist_clear"), () =>
            {
                if (!Ask(T_("hist_clear_ask"))) return;
                history.Clear();
                list.Children.Clear();
                list.Children.Add(Line(T_("hist_empty"), true, new Thickness(0)));
            });
            clear.IsEnabled = history.Entries.Count > 0;
            Action_(buttons, T_("close"), d.Close);
            Open(d);
            if (redo != null) Redo(redo.Spec);
        }

        void Reveal(string file)
        {
            try
            {
                if (File.Exists(file)) Process.Start("explorer.exe", "/select,\"" + file + "\"");
                else if (Directory.Exists(Path.GetDirectoryName(file))) Process.Start("explorer.exe", "\"" + Path.GetDirectoryName(file) + "\"");
                else Fail("err_not_found");
            }
            catch (Exception) { Fail("err_generic"); }
        }

        void Redo(JobSpec spec)
        {
            if (running != null || !EnsureFFmpeg()) return;
            try
            {
                var job = spec.Build(path => JobSpec.Probe(ff, path));
                if (!CodecSupported(job)) throw new UserError("err_encoder");
                if ((File.Exists(job.Output) || Queued(job.Output)) && !Ask(T_("ask_overwrite", job.Output))) return;
                RunJob(job, false, null, null);
            }
            catch (UserError ex) { Fail(ex.Message); Show(Describe(ex), MessageBoxImage.Error); }
            catch (Exception ex) { Fail("err_generic"); Show(ex.Message, MessageBoxImage.Error); }
        }

        bool Queued(string output)
        {
            return queue.Exists(j => string.Equals(j.Output, output, StringComparison.OrdinalIgnoreCase));
        }

        void ShowQueueCount()
        {
            E<Button>("QueueButton").Content = T_("queue_view", queue.Count);
        }

        void AddToQueue()
        {
            if (running != null || !EnsureFFmpeg()) return;
            Guard(() =>
            {
                var job = Prepare();
                if (job == null) return;
                queue.Add(job);
                ShowQueueCount();
                SuggestOutput();
                E<ProgressBar>("Bar").Value = 0;
                Status("queue_added", queue.Count);
            });
        }

        void ShowQueue()
        {
            if (running != null) return;
            var d = Dialog(T_("queue_title"), 720, QueueDialogHeight);
            var list = new ListBox();
            list.SetResourceReference(Control.BackgroundProperty, "Ctl");
            list.SetResourceReference(Control.ForegroundProperty, "Text");
            list.SetResourceReference(Control.BorderBrushProperty, "Line");
            var empty = Line(T_("queue_empty"), true, new Thickness(0, 0, 0, 10));
            DockPanel.SetDock(empty, Dock.Top);
            var body = new DockPanel();
            body.Children.Add(empty);
            body.Children.Add(list);
            StackPanel buttons;
            Frame(d, body, out buttons);
            bool run = false;
            Button up = null, down = null, remove = null, all = null;
            Action<int> refresh = select =>
            {
                list.Items.Clear();
                foreach (var job in queue)
                {
                    var spec = job.ToSpec();
                    list.Items.Add((list.Items.Count + 1) + ".  " + T_("nav_" + job.Tool.ToLowerInvariant()) + "  ·  " +
                        Path.GetFileName(spec.Inputs[0]) + (spec.Inputs.Count > 1 ? " +" + (spec.Inputs.Count - 1) : "") + "  →  " + Path.GetFileName(job.Output));
                }
                list.SelectedIndex = Math.Min(select, queue.Count - 1);
                empty.Visibility = queue.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                up.IsEnabled = down.IsEnabled = remove.IsEnabled = all.IsEnabled = queue.Count > 0;
                ShowQueueCount();
            };
            Action<int> shift = delta =>
            {
                int i = list.SelectedIndex, j = i + delta;
                if (i < 0 || j < 0 || j >= queue.Count) return;
                var t = queue[i]; queue[i] = queue[j]; queue[j] = t;
                refresh(j);
            };
            up = Action_(buttons, T_("up"), () => shift(-1));
            down = Action_(buttons, T_("down"), () => shift(1));
            remove = Action_(buttons, T_("remove"), () => { int i = list.SelectedIndex; if (i >= 0) { queue.RemoveAt(i); refresh(i); } });
            all = Action_(buttons, T_("queue_runall"), () => { run = true; d.Close(); });
            Action_(buttons, T_("close"), d.Close);
            refresh(0);
            int before = queue.Count;
            Open(d);
            if (queue.Count != before) SuggestOutput();
            if (run) RunQueue();
        }

        void RunQueue()
        {
            if (running != null || queue.Count == 0 || !EnsureFFmpeg()) return;
            NextInQueue(queue.Count, 0, 0);
        }

        void NextInQueue(int total, int done, int failures)
        {
            if (queue.Count == 0)
            {
                prefix = "";
                SuggestOutput();
                Status("queue_done", done, failures);
                Notifier.Finished(Window, settings.Notify, failures == 0);
                return;
            }
            var job = queue[0];
            prefix = T_("queue_item", done + failures + 1, total) + " · ";
            Action<bool> finished = ok =>
            {
                queue.Remove(job);
                ShowQueueCount();
                NextInQueue(total, done + (ok ? 1 : 0), failures + (ok ? 0 : 1));
            };
            RunJob(job, true, () => finished(true), cancelled =>
            {
                if (!cancelled) { finished(false); return; }
                prefix = "";
                Status("queue_stopped", queue.Count);
            });
        }

        bool Message(string text, bool question, bool error)
        {
            var d = Dialog("ClipKnife", 460, MessageDialogHeight);
            d.SizeToContent = SizeToContent.Height;
            d.MinHeight = 150;
            d.ResizeMode = ResizeMode.NoResize;
            var body = Line(text, false, new Thickness(0));
            body.FontSize = 14;
            StackPanel buttons;
            Frame(d, new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 360 }, out buttons);
            bool result = false;
            if (question)
            {
                var yes = Action_(buttons, T_("yes"), () => { result = true; d.Close(); });
                yes.IsDefault = true;
                Action_(buttons, T_("no"), d.Close).IsCancel = true;
            }
            else Action_(buttons, T_("ok"), d.Close).IsDefault = true;
            Open(d);
            return result;
        }

        void ShowError(Exception error)
        {
            var known = error as UserError;
            string detail = known != null ? known.Detail : error.Message;
            bool ffmpeg = known != null && known.Message == "err_ffmpeg";
            if (!ffmpeg) { Show(Describe(error), MessageBoxImage.Error); return; }
            int choice = Choose(Describe(error), T_("ok"), T_("err_report"), T_("err_copy"));
            if (choice == 1) Process.Start(ErrorReport.IssueUrl(BuildInfo.Repository, BuildInfo.Version, known.Command, detail));
            else if (choice == 2) { try { Clipboard.SetText(ErrorReport.Body(BuildInfo.Version, known.Command, detail)); } catch (Exception logged) { Log.Error("Panels#clip", logged); } }
        }

        int Choose(string text, params string[] options)
        {
            var d = Dialog("ClipKnife", 500, MessageDialogHeight);
            d.SizeToContent = SizeToContent.Height;
            d.MinHeight = 150;
            d.ResizeMode = ResizeMode.NoResize;
            var body = Line(text, false, new Thickness(0));
            body.FontSize = 14;
            StackPanel buttons;
            Frame(d, new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 360 }, out buttons);
            int result = -1;
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                var b = Action_(buttons, options[i], () => { result = index; d.Close(); });
                if (i == 0) b.IsDefault = true;
            }
            Open(d);
            return result;
        }

        string AskName(string current)
        {
            var d = Dialog(T_("pre_name"), 420, NameDialogHeight);
            d.ResizeMode = ResizeMode.NoResize;
            var box = new TextBox { Text = current, VerticalAlignment = VerticalAlignment.Top, MaxLength = 60 };
            StackPanel buttons;
            Frame(d, box, out buttons);
            string result = null;
            var ok = Action_(buttons, T_("ok"), () =>
            {
                if (box.Text.Trim().Length == 0) return;
                result = box.Text.Trim();
                d.Close();
            });
            ok.IsDefault = true;
            Action_(buttons, T_("cancel"), d.Close);
            d.Loaded += (s, e) => { box.Focus(); box.SelectAll(); };
            Open(d);
            return result;
        }
    }
}
