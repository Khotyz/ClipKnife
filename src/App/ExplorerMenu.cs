using Microsoft.Win32;
using ClipKnife.Core;

namespace ClipKnife.App
{
    static class ExplorerMenu
    {
        public static void Register(string exe)
        {
            foreach (var verb in ShellVerbs.All)
                using (var key = Registry.CurrentUser.CreateSubKey(ShellVerbs.Root + "\\" + verb.Key))
                {
                    key.SetValue("", Strings.Get(verb.Label));
                    key.SetValue("Icon", "\"" + exe + "\",0");
                    using (var command = key.CreateSubKey("command")) command.SetValue("", ShellVerbs.Command(exe, verb.Tool));
                }
        }

        public static void Unregister()
        {
            foreach (var verb in ShellVerbs.All)
                Registry.CurrentUser.DeleteSubKeyTree(ShellVerbs.Root + "\\" + verb.Key, false);
        }
    }
}
