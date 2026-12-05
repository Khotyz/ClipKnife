using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Win32;
using ClipKnife.Core;

namespace ClipKnife.App
{
    static class ShellComponent
    {
        public static bool Windows11
        {
            get
            {
                try
                {
                    using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                    {
                        int build;
                        return key != null && int.TryParse(key.GetValue("CurrentBuildNumber") as string, out build) && build >= 22000;
                    }
                }
                catch (Exception) { return false; }
            }
        }

        public static bool Included
        {
            get { return Assembly.GetExecutingAssembly().GetManifestResourceInfo(ShellPackage.Package) != null; }
        }

        public static bool Available { get { return Windows11 && Included; } }

        static string Root
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClipKnife", "shell"); }
        }

        static string PowerShell
        {
            get { return Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"); }
        }

        public static void Install(string exe)
        {
            string folder = Path.Combine(Root, ShellPackage.Version);
            string log = Path.Combine(folder, "error.txt");
            Directory.CreateDirectory(folder);
            File.Delete(log);
            Extract(ShellPackage.Library, folder);
            Extract(ShellPackage.Package, folder);
            Extract("logo.png", folder);
            Keep(Path.Combine(folder, "ClipKnife.exe"), () => File.Copy(exe, Path.Combine(folder, "ClipKnife.exe"), true));

            if (Registered() == true) Run(ShellPackage.RemoveScript());
            int code = Elevated(ShellPackage.AddScript(folder, log));
            if (code != 0 || Registered() == false)
                throw new UserError("err_shell_register", File.Exists(log) ? File.ReadAllText(log, Encoding.UTF8).Trim() : "");
        }

        public static void Remove()
        {
            Run(ShellPackage.RemoveScript());
            if (Registered() == true) Elevated(ShellPackage.RemoveScript());
            if (Registered() == true) throw new UserError("err_shell");
            try { if (Directory.Exists(Root)) Directory.Delete(Root, true); }
            catch (Exception) { }
        }

        public static bool? Registered()
        {
            try
            {
                int code = Run(ShellPackage.QueryScript()).Code;
                if (code == 0) return true;
                if (code == 3) return false;
            }
            catch (Exception) { }
            return null;
        }

        static ProcResult Run(string script)
        {
            return Proc.Run(PowerShell, new[] { "-NoProfile", "-NonInteractive", "-EncodedCommand", Convert.ToBase64String(Encoding.Unicode.GetBytes(script)) }, 90000);
        }

        static int Elevated(string script)
        {
            var start = new ProcessStartInfo(PowerShell, ShellPackage.Arguments(script))
            {
                UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden
            };
            try
            {
                using (var process = Process.Start(start))
                {
                    if (!process.WaitForExit(180000)) throw new UserError("err_shell_register");
                    return process.ExitCode;
                }
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223) throw new UserError("err_shell_denied");
                throw;
            }
        }

        static void Extract(string resource, string folder)
        {
            string target = Path.Combine(folder, resource);
            Keep(target, () =>
            {
                using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
                using (var output = File.Create(target)) input.CopyTo(output);
            });
        }

        static void Keep(string target, Action write)
        {
            try { write(); }
            catch (IOException) { if (!File.Exists(target)) throw; }
            catch (UnauthorizedAccessException) { if (!File.Exists(target)) throw; }
        }
    }
}
