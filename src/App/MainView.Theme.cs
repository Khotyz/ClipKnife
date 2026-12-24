using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ClipKnife.Core;

namespace ClipKnife.App
{
    public partial class MainView
    {
        static readonly string[,] DarkPalette =
        {
            { "Bg", "#1C1D21" }, { "Side", "#151619" }, { "Text", "#FFFFFF" }, { "Sub", "#B8FFFFFF" }, { "CardBg", "#0DFFFFFF" },
            { "Panel", "#26272C" }, { "Line", "#22FFFFFF" }, { "Ctl", "#12FFFFFF" }, { "Hover", "#22FFFFFF" }, { "Accent", "#FF7A45" }, { "OnAccent", "#160800" }
        };

        static readonly string[,] LightPalette =
        {
            { "Bg", "#F3F3F6" }, { "Side", "#E8E8EE" }, { "Text", "#1A1A1A" }, { "Sub", "#A0000000" }, { "CardBg", "#FFFFFF" },
            { "Panel", "#FFFFFF" }, { "Line", "#22000000" }, { "Ctl", "#0A000000" }, { "Hover", "#14000000" }, { "Accent", "#E8590C" }, { "OnAccent", "#FFFFFF" }
        };

        bool themeFilling;

        public static bool SystemUsesLightTheme()
        {
            try
            {
                object value = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                return !(value is int) || (int)value != 0;
            }
            catch (Exception logged) { Log.Error("MainView.Theme#1", logged); return false; }
        }

        public static bool ResolveLight(string mode)
        {
            return mode == "light" || (mode != "dark" && SystemUsesLightTheme());
        }

        void ApplyTheme()
        {
            var palette = ResolveLight(settings.Theme) ? LightPalette : DarkPalette;
            for (int i = 0; i < palette.GetLength(0); i++)
                Window.Resources[palette[i, 0]] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(palette[i, 1]));
            TitleBar.Paint(Window);
        }

        void WireTheme()
        {
            E<ComboBox>("ThemeBox").SelectionChanged += (s, e) =>
            {
                if (themeFilling) return;
                var item = E<ComboBox>("ThemeBox").SelectedItem as ComboBoxItem;
                if (item == null || (string)item.Tag == settings.Theme) return;
                settings.Theme = (string)item.Tag;
                settings.Save();
                ApplyTheme();
            };
            Microsoft.Win32.UserPreferenceChangedEventHandler changed = (s, e) =>
            {
                if (e.Category != Microsoft.Win32.UserPreferenceCategory.General || settings.Theme != "system") return;
                Window.Dispatcher.BeginInvoke(new Action(ApplyTheme));
            };
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += changed;
            Window.Closed += (s, e) => Microsoft.Win32.SystemEvents.UserPreferenceChanged -= changed;
        }

        void FillThemeBox()
        {
            var box = E<ComboBox>("ThemeBox");
            themeFilling = true;
            try
            {
                box.Items.Clear();
                foreach (var mode in Settings.Themes)
                {
                    var item = new ComboBoxItem { Content = T_("theme_" + mode), Tag = mode };
                    box.Items.Add(item);
                    if (mode == settings.Theme) box.SelectedItem = item;
                }
            }
            finally { themeFilling = false; }
        }
    }
}
