using System;
using System.Reflection;
using System.Windows;
using ClipKnife.Core;

[assembly: AssemblyTitle("ClipKnife")]
[assembly: AssemblyProduct("ClipKnife")]
[assembly: AssemblyDescription("Portable video toolkit with GPU encoding")]
[assembly: AssemblyVersion(BuildInfo.Version + ".0")]
[assembly: AssemblyFileVersion(BuildInfo.Version + ".0")]

namespace ClipKnife.App
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length >= 1 && args[0] == Updater.SelfTestFlag) Environment.Exit(SelfTest(args.Length > 1 ? args[1] : null));
            string exe = Assembly.GetExecutingAssembly().Location;
            if (Updater.NeedsRollback(exe) && Updater.Rollback(exe))
            {
                System.Diagnostics.Process.Start(exe);
                return;
            }
            var app = new Application();
            app.DispatcherUnhandledException += (s, e) => { Log.Error("Unhandled", e.Exception); MessageBox.Show(e.Exception.Message, "ClipKnife"); e.Handled = true; };
            var main = new MainView(args);
            app.Run(main.Window);
        }

        static int SelfTest(string expected)
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                if (expected != null && expected != BuildInfo.Version) return 3;
                foreach (var name in new[] { "MainWindow.xaml", "index.html", "studio.js", "logo.png" })
                    if (asm.GetManifestResourceStream(name) == null) return 4;
                if (Strings.Get("err_update").Length == 0) return 5;
                return 0;
            }
            catch (Exception e) { Log.Error("SelfTest", e); return 1; }
        }
    }
}
