using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using ClipKnife.Core;

namespace ClipKnife.App
{
    public static class TitleBar
    {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static void Apply(Window window)
        {
            window.SourceInitialized += (s, e) => Paint(window);
            if (new WindowInteropHelper(window).Handle != IntPtr.Zero) Paint(window);
        }

        public static void Paint(Window window)
        {
            try
            {
                var handle = new WindowInteropHelper(window).Handle;
                if (handle == IntPtr.Zero) return;
                var back = Color("Bg", window);
                var text = Color("Text", window);
                int dark = (back.R + back.G + back.B) / 3 < 128 ? 1 : 0;
                if (DwmSetWindowAttribute(handle, 20, ref dark, 4) != 0) DwmSetWindowAttribute(handle, 19, ref dark, 4);
                int caption = Colorref(back), foreground = Colorref(text), border = Colorref(back);
                DwmSetWindowAttribute(handle, 35, ref caption, 4);
                DwmSetWindowAttribute(handle, 36, ref foreground, 4);
                DwmSetWindowAttribute(handle, 34, ref border, 4);
            }
            catch (Exception logged) { Log.Error("TitleBar#1", logged); }
        }

        static System.Windows.Media.Color Color(string key, Window window)
        {
            var brush = window.TryFindResource(key) as SolidColorBrush;
            return brush == null ? Colors.Black : brush.Color;
        }

        static int Colorref(System.Windows.Media.Color c) { return c.R | (c.G << 8) | (c.B << 16); }
    }
}
