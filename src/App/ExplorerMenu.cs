using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using ClipKnife.Core;

namespace ClipKnife.App
{
    static class ExplorerMenu
    {
        [DllImport("shell32.dll")]
        static extern void SHChangeNotify(int eventId, int flags, IntPtr first, IntPtr second);

        public static void Apply(Settings settings, string exe)
        {
            bool on = settings.Get("shell_menu", "0") == "1";
            bool modern = settings.Get("shell_win11", "0") == "1";
            foreach (var verb in ShellVerbs.All)
            {
                bool shown = on && settings.Get("shell_" + verb.Tool, "1") == "1";
                if (shown && !modern) Register(verb, exe);
                else Registry.CurrentUser.DeleteSubKeyTree(ShellVerbs.Root + "\\" + verb.Key, false);
                if (!on && !modern) continue;
                using (var key = Registry.CurrentUser.CreateSubKey(ShellVerbs.Settings))
                {
                    key.SetValue("Exe", exe);
                    key.SetValue(verb.Name, shown ? 1 : 0, RegistryValueKind.DWord);
                    key.SetValue(verb.Name + ".Label", Strings.Get(verb.Label));
                }
            }
            if (!on && !modern) Registry.CurrentUser.DeleteSubKeyTree(ShellVerbs.Settings, false);
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }

        static void Register(ShellVerb verb, string exe)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(ShellVerbs.Root + "\\" + verb.Key))
            {
                key.SetValue("", Strings.Get(verb.Label));
                key.SetValue("Icon", "\"" + exe + "\",0");
                using (var command = key.CreateSubKey("command")) command.SetValue("", ShellVerbs.Command(exe, verb.Tool));
            }
        }
    }
}
