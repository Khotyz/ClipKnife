using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ClipKnife.Core
{
    public static class EncoderCache
    {
        public const int MaxAgeDays = 7;

        public static string Key(string ffmpeg, string preference)
        {
            var info = new FileInfo(ffmpeg);
            string build = info.Exists ? info.Length.ToString(CultureInfo.InvariantCulture) + "." + info.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture) : "missing";
            return ffmpeg + "|" + build + "|" + (preference ?? "auto") + "|" + BuildInfo.Version;
        }

        public static string Serialize(Dictionary<Codec, Dictionary<Vendor, string>> matrix)
        {
            var sb = new StringBuilder();
            foreach (var codec in matrix)
                foreach (var vendor in codec.Value)
                    sb.Append(codec.Key).Append(':').Append(vendor.Key).Append('=').Append(vendor.Value).Append(';');
            return sb.ToString();
        }

        public static bool TryParse(string text, out Dictionary<Codec, Dictionary<Vendor, string>> matrix)
        {
            matrix = new Dictionary<Codec, Dictionary<Vendor, string>>();
            if (text == null) return false;
            foreach (var item in text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int colon = item.IndexOf(':'), equals = item.IndexOf('=');
                Codec codec;
                Vendor vendor;
                if (colon < 0 || equals < colon || !Enum.TryParse(item.Substring(0, colon), out codec) || !Enum.TryParse(item.Substring(colon + 1, equals - colon - 1), out vendor)) return false;
                string name = item.Substring(equals + 1);
                if (name.Length == 0) return false;
                if (!matrix.ContainsKey(codec)) matrix[codec] = new Dictionary<Vendor, string>();
                matrix[codec][vendor] = name;
            }
            return matrix.Count > 0;
        }

        public static bool Fresh(string stamp, DateTime now)
        {
            long ticks;
            if (!long.TryParse(stamp, NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks)) return false;
            var then = new DateTime(ticks, DateTimeKind.Utc);
            return now >= then && now - then < TimeSpan.FromDays(MaxAgeDays);
        }
    }
}
