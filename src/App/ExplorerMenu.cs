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

        public static bool Installed()
        {
            try
            {
                foreach (var verb in ShellVerbs.All)
                    using (var key = Registry.CurrentUser.OpenSubKey(ShellVerbs.Root + "\\" + verb.Key))
                        if (key != null) return true;
            }
            catch (Exception logged) { Log.Error("ExplorerMenu#1", logged); }
            return false;
        }

        public static void Adopt(Settings settings)
        {
            try
            {
                using (var saved = Registry.CurrentUser.OpenSubKey(ShellVerbs.Settings))
                    foreach (var verb in ShellVerbs.All)
                    {
                        object value = saved == null ? null : saved.GetValue(verb.Name);
                        if (value is int) settings.SetShellVerb(verb.Tool, (int)value == 1);
                        else
                            using (var key = Registry.CurrentUser.OpenSubKey(ShellVerbs.Root + "\\" + verb.Key))
                                settings.SetShellVerb(verb.Tool, key != null);
                    }
            }
            catch (Exception logged) { Log.Error("ExplorerMenu#2", logged); }
        }

        public static void Apply(Settings settings, string exe)
        {
            bool on = settings.ShellMenu;
            bool modern = settings.ShellWindows11;
            foreach (var verb in ShellVerbs.All)
            {
                bool shown = on && settings.ShellVerb(verb.Tool);
                if (shown && !modern) Register(verb, exe);
                else Registry.CurrentUser.DeleteSubKeyTree(ShellVerbs.Root + "\\" + verb.Key, false);
                if (!on && !modern) continue;
                using (var key = Registry.CurrentUser.CreateSubKey(ShellVerbs.Settings))
                {
                    key.SetValue("Exe", exe);
                    key.SetValue(verb.Name, shown ? 1 : 0, RegistryValueKind.DWord);
                    key.SetValue(verb.Name + ".Label", Strings.Get(verb.Label));
                    key.SetValue(verb.Name + ".Types", ShellVerbs.TypeList(verb));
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
                key.SetValue("AppliesTo", ShellVerbs.AppliesTo(verb));
                using (var command = key.CreateSubKey("command")) command.SetValue("", ShellVerbs.Command(exe, verb.Tool));
            }
        }
    }
}
