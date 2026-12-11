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
            var app = new Application();
            app.DispatcherUnhandledException += (s, e) => { MessageBox.Show(e.Exception.Message, "ClipKnife"); e.Handled = true; };
            var main = new MainView(args);
            app.Run(main.Window);
        }
    }
}
