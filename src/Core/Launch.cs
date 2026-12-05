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
    }

    public static class ShellVerbs
    {
        public const string Root = @"Software\Classes\*\shell";
        public const string Settings = @"Software\ClipKnife\ShellMenu";

        public static readonly ShellVerb[] All =
        {
            new ShellVerb { Name = "Compress", Key = "ClipKnife.Compress", Tool = "compress", Label = "shell_compress",
                Clsid = "9D75D5C3-2B61-48A2-A719-12AC88ABE9D1" },
            new ShellVerb { Name = "Convert", Key = "ClipKnife.Convert", Tool = "convert", Label = "shell_convert",
                Clsid = "723FBE2B-DAB3-40F8-A41D-0CD6CE6036FB" },
            new ShellVerb { Name = "Audio", Key = "ClipKnife.Audio", Tool = "audio", Label = "shell_audio",
                Clsid = "7090B38C-072D-4D1F-9BCF-920680C1E01F" }
        };

        public static string Command(string exe, string tool) { return "\"" + exe + "\" \"%1\" --tool " + tool; }
    }

    public static class ShellPackage
    {
        public const string Name = "Khotyz.ClipKnife.Shell";
        public const string Version = "1.0.0.0";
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

        public static string AddScript(string folder, string log)
        {
            return "$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; try { Add-AppxPackage -Path " +
                Quoted(folder + "\\" + Package) + " -ExternalLocation " + Quoted(folder) +
                " -AllowUnsigned } catch { Set-Content -LiteralPath " + Quoted(log) + " -Value $_.Exception.Message -Encoding UTF8; exit 1 }";
        }

        public static string QueryScript()
        {
            return "$ProgressPreference = 'SilentlyContinue'; if (Get-AppxPackage -Name " + Quoted(Name) + ") { exit 0 } else { exit 3 }";
        }

        public static string RemoveScript()
        {
            return "$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; Get-AppxPackage -Name " + Quoted(Name) + " | Remove-AppxPackage";
        }

        public static string Arguments(string script)
        {
            return "-NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        }
    }
}
