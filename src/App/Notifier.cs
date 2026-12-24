using System;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ClipKnife.App
{
    static class Notifier
    {
        const uint FlashAll = 3, FlashUntilForeground = 12;

        [StructLayout(LayoutKind.Sequential)]
        struct FlashInfo
        {
            public uint Size;
            public IntPtr Window;
            public uint Flags, Count, Timeout;
        }

        [DllImport("user32.dll")]
        static extern bool FlashWindowEx(ref FlashInfo info);

        public static void Finished(Window window, bool enabled, bool success)
        {
            if (!enabled || window.IsActive) return;
            try
            {
                var info = new FlashInfo { Size = (uint)Marshal.SizeOf(typeof(FlashInfo)), Window = new WindowInteropHelper(window).Handle, Flags = FlashAll | FlashUntilForeground, Count = uint.MaxValue };
                FlashWindowEx(ref info);
                (success ? SystemSounds.Asterisk : SystemSounds.Hand).Play();
            }
            catch (Exception logged) { ClipKnife.Core.Log.Error("Notifier#1", logged); }
        }
    }
}
