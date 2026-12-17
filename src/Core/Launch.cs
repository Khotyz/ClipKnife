using System;
using System.Collections.Generic;
using System.Text;

namespace ClipKnife.Core
{
    public class LaunchArgs
    {
        public string Tool;
        public List<string> Files = new List<string>();

        public static LaunchArgs Parse(string[] args, IEnumerable<string> tools)
        {
            var result = new LaunchArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--tool")
                {
                    if (i + 1 >= args.Length) break;
                    string wanted = args[++i];
                    foreach (var t in tools)
                        if (string.Equals(t, wanted, StringComparison.OrdinalIgnoreCase)) result.Tool = t;
                }
                else if (args[i].Length > 0) result.Files.Add(args[i]);
            }
            return result;
        }
    }

    public class ShellVerb
    {
        public string Name, Key, Tool, Label, Clsid;
        public string[] Types;
    }

    public static class ShellVerbs
    {
        public const string Root = @"Software\Classes\*\shell";
        public const string Settings = @"Software\ClipKnife\ShellMenu";

        public static readonly string[] VideoTypes = { ".mp4", ".mkv", ".mov", ".avi", ".webm", ".m4v", ".ts", ".mts", ".m2ts", ".wmv", ".flv", ".mpg", ".mpeg", ".3gp", ".gif" };
        public static readonly string[] AudioTypes = { ".mp3", ".m4a", ".wav", ".flac", ".ogg", ".opus", ".aac" };

        static string[] Join(string[] first, string[] second)
        {
            var all = new List<string>(first);
            all.AddRange(second);
            return all.ToArray();
        }

        public static string AppliesTo(ShellVerb verb)
        {
            var parts = new List<string>();
            foreach (var type in verb.Types) parts.Add("System.FileExtension:=" + type);
            return string.Join(" OR ", parts.ToArray());
        }

        public static string TypeList(ShellVerb verb) { return string.Join(";", verb.Types); }

        public static bool Supports(ShellVerb verb, string path)
        {
            string extension = System.IO.Path.GetExtension(path ?? "");
            foreach (var type in verb.Types)
                if (string.Equals(type, extension, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static readonly ShellVerb[] All =
        {
            new ShellVerb { Name = "Compress", Key = "ClipKnife.Compress", Tool = "compress", Label = "shell_compress",
                Clsid = "9D75D5C3-2B61-48A2-A719-12AC88ABE9D1",
                Types = VideoTypes },
            new ShellVerb { Name = "Convert", Key = "ClipKnife.Convert", Tool = "convert", Label = "shell_convert",
                Clsid = "723FBE2B-DAB3-40F8-A41D-0CD6CE6036FB",
                Types = VideoTypes },
            new ShellVerb { Name = "Audio", Key = "ClipKnife.Audio", Tool = "audio", Label = "shell_audio",
                Clsid = "7090B38C-072D-4D1F-9BCF-920680C1E01F",
                Types = null },
            new ShellVerb { Name = "Crop", Key = "ClipKnife.Crop", Tool = "crop", Label = "shell_crop",
                Clsid = "C8F0A7D2-5B1E-4C39-9A64-2E7D13B8F5A6",
                Types = VideoTypes }
        };

        static ShellVerbs()
        {
            foreach (var verb in All)
                if (verb.Types == null) verb.Types = Join(VideoTypes, AudioTypes);
        }

        public static string Command(string exe, string tool) { return "\"" + exe + "\" \"%1\" --tool " + tool; }
    }

    public enum PackageState { Unknown, Missing, Current, Outdated }

    public static class ShellPackage
    {
        public const string Name = "Khotyz.ClipKnife.Shell";
        public const string Version = "1.1.1.0";
        public const string Clsid = "31B3ABA0-D95C-41F2-9079-57A1EF0CD34E";
        public const string Library = "ClipKnife.Shell.dll";
        public const string Package = "ClipKnife.Shell.msix";

        public static string Quoted(string text)
        {
            var result = new StringBuilder("'");
            foreach (char c in text)
            {
                result.Append(c);
                if (c == '\'' || (c >= '\u2018' && c <= '\u201B')) result.Append(c);
            }
            return result.Append('\'').ToString();
        }

        public static string ReleaseScript()
        {
            return "Get-Process dllhost -ErrorAction SilentlyContinue | ForEach-Object { try { if ($_.Modules | Where-Object { $_.ModuleName -eq " + Quoted(Library) +
                " }) { $_.Kill(); $_.WaitForExit(5000) | Out-Null } } catch { } }; ";
        }

        public static string AddScript(string folder, string log)
        {
            return "$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; try { " + ReleaseScript() + "Get-AppxPackage -Name " + Quoted(Name) +
                " | Remove-AppxPackage; Add-AppxPackage -Path " +
                Quoted(folder + "\\" + Package) + " -ExternalLocation " + Quoted(folder) +
                " -AllowUnsigned } catch { Set-Content -LiteralPath " + Quoted(log) + " -Value $_.Exception.Message -Encoding UTF8; exit 1 }";
        }

        public static PackageState State(int code)
        {
            return code == 0 ? PackageState.Current : code == 3 ? PackageState.Missing : code == 4 ? PackageState.Outdated : PackageState.Unknown;
        }

        public static string QueryScript()
        {
            return "$ProgressPreference = 'SilentlyContinue'; $package = Get-AppxPackage -Name " + Quoted(Name) +
                "; if (-not $package) { exit 3 }; if ($package.Version -ne " + Quoted(Version) + ") { exit 4 }; exit 0";
        }

        public static string RemoveScript()
        {
            return "$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; " + ReleaseScript() + "Get-AppxPackage -Name " + Quoted(Name) + " | Remove-AppxPackage";
        }

        public static string Arguments(string script)
        {
            return "-NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        }
    }
}
