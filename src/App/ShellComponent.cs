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

        public static void Install(string exe, JobContext ctx)
        {
            string folder = Path.Combine(Root, ShellPackage.Version);
            string log = Path.Combine(folder, "error.txt");
            Directory.CreateDirectory(folder);
            File.Delete(log);
            Extract(ShellPackage.Library, folder);
            Extract(ShellPackage.Package, folder);
            Extract("logo.png", folder);
            Keep(Path.Combine(folder, "ClipKnife.exe"), () => File.Copy(exe, Path.Combine(folder, "ClipKnife.exe"), true));

            int code = Elevated(ShellPackage.AddScript(folder, log), ctx);
            var state = State();
            if (code != 0 || state == PackageState.Missing || state == PackageState.Outdated)
                throw new UserError("err_shell_register", File.Exists(log) ? File.ReadAllText(log, Encoding.UTF8).Trim() : "");
            foreach (var old in Directory.GetDirectories(Root))
            {
                if (string.Equals(Path.GetFileName(old), ShellPackage.Version, StringComparison.OrdinalIgnoreCase)) continue;
                try { Directory.Delete(old, true); }
                catch (Exception logged) { Log.Error("ShellComponent#1", logged); }
            }
        }

        public static void Remove(JobContext ctx)
        {
            if (Installed()) Elevated(ShellPackage.RemoveScript(), ctx);
            if (Installed()) throw new UserError("err_shell");
            try { if (Directory.Exists(Root)) Directory.Delete(Root, true); }
            catch (Exception logged) { Log.Error("ShellComponent#2", logged); }
        }

        public static PackageState State()
        {
            try { return ShellPackage.State(Run(ShellPackage.QueryScript()).Code); }
            catch (Exception) { return PackageState.Unknown; }
        }

        static bool Installed()
        {
            var state = State();
            return state == PackageState.Current || state == PackageState.Outdated;
        }

        static ProcResult Run(string script)
        {
            return Proc.Run(PowerShell, new[] { "-NoProfile", "-NonInteractive", "-EncodedCommand", Convert.ToBase64String(Encoding.Unicode.GetBytes(script)) }, 30000);
        }

        static int Elevated(string script, JobContext ctx)
        {
            var start = new ProcessStartInfo(PowerShell, ShellPackage.Arguments(script))
            {
                UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden
            };
            try
            {
                using (var process = Process.Start(start))
                {
                    for (int waited = 0; !process.WaitForExit(300); waited += 300)
                    {
                        ctx.ThrowIfCancelled();
                        if (waited >= 150000) throw new UserError("err_shell_register");
                    }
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
