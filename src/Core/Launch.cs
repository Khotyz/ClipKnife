using System;
using System.Collections.Generic;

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
        public string Key, Tool, Label;
    }

    public static class ShellVerbs
    {
        public const string Root = @"Software\Classes\*\shell";

        public static readonly ShellVerb[] All =
        {
            new ShellVerb { Key = "ClipKnife.Compress", Tool = "compress", Label = "shell_compress" },
            new ShellVerb { Key = "ClipKnife.Convert", Tool = "convert", Label = "shell_convert" },
            new ShellVerb { Key = "ClipKnife.Audio", Tool = "audio", Label = "shell_audio" }
        };

        public static string Command(string exe, string tool) { return "\"" + exe + "\" \"%1\" --tool " + tool; }
    }
}
