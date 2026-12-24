using System;
using System.Text;
using System.Text.RegularExpressions;

namespace ClipKnife.Core
{
    public static class ErrorReport
    {
        public const int SummaryLimit = 1500;
        const int UrlBodyLimit = 3000;

        static readonly string[][] hints =
        {
            new[] { "No space left on device", "err_hint_disk" },
            new[] { "Permission denied|being used by another process|Access is denied", "err_hint_access" },
            new[] { "Unknown encoder|Encoder not found|Error while opening encoder|OpenEncodeSessionEx|No capable devices|Cannot load nvcuda|DLL .* failed to open|Failed to create", "err_hint_encoder" },
            new[] { "No such file or directory|Invalid data found when processing input|moov atom not found|does not contain any stream", "err_hint_input" },
            new[] { "Invalid argument|Option not found|Unrecognized option|not supported", "err_hint_invalid" }
        };

        public static string Summary(string detail)
        {
            if (detail == null) return "";
            detail = detail.Trim();
            if (detail.Length <= SummaryLimit) return detail;
            int cut = detail.LastIndexOf('\n', SummaryLimit);
            if (cut < SummaryLimit / 2) cut = SummaryLimit;
            return detail.Substring(0, cut).TrimEnd() + "\n…";
        }

        public static string Hint(string detail)
        {
            if (string.IsNullOrEmpty(detail)) return null;
            foreach (var h in hints)
                if (Regex.IsMatch(detail, h[0], RegexOptions.IgnoreCase)) return h[1];
            return null;
        }

        public static string Sanitize(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string result = text;
            string profile = Environment.GetEnvironmentVariable("USERPROFILE");
            if (!string.IsNullOrEmpty(profile)) result = Regex.Replace(result, Regex.Escape(profile), "%USER%", RegexOptions.IgnoreCase);
            string user = Environment.UserName;
            if (!string.IsNullOrEmpty(user) && user.Length > 2) result = Regex.Replace(result, Regex.Escape(user), "%USER%", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"(?i)([A-Z]:\\Users\\)[^\\/""\s]+", "$1%USER%");
            result = Regex.Replace(result, @"(/home/|/Users/)[^/""\s]+", "$1%USER%");
            return result;
        }

        public static string Body(string version, string command, string detail)
        {
            var sb = new StringBuilder();
            sb.Append("ClipKnife ").Append(version).Append("\n\n");
            if (!string.IsNullOrEmpty(command)) sb.Append("Command:\n```\n").Append(Sanitize(command)).Append("\n```\n\n");
            sb.Append("Error:\n```\n").Append(Sanitize(Summary(detail))).Append("\n```\n");
            return sb.ToString();
        }

        public static string IssueUrl(string repository, string version, string command, string detail)
        {
            string logs = "Command:\n" + Sanitize(command ?? "") + "\n\nError:\n" + Sanitize(Summary(detail));
            if (logs.Length > UrlBodyLimit) logs = logs.Substring(0, UrlBodyLimit);
            return "https://github.com/" + repository + "/issues/new?template=bug_report.yml&title=" + Uri.EscapeDataString("[Bug] FFmpeg error") + "&version=" + Uri.EscapeDataString(version) + "&logs=" + Uri.EscapeDataString(logs);
        }
    }
}
