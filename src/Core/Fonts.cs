using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace ClipKnife.Core
{
    public class FontFile
    {
        public string Family { get; set; }
        public string File { get; set; }
        public int Weight { get; set; }
    }

    public class FontCatalog
    {
        public const string MetadataUrl = "https://fonts.google.com/metadata/fonts";
        public const string ApiUrl = "https://api.fontsource.org/v1/fonts/";
        const int Keep = 48;

        public static readonly string[] Builtin =
        {
            "Montserrat", "Poppins", "Bebas Neue", "Anton", "Oswald", "Inter", "Roboto", "Bangers", "Luckiest Guy",
            "Archivo Black", "Permanent Marker", "Rubik", "Lilita One", "Fredoka", "Barlow Condensed", "Black Ops One",
            "Russo One", "Paytone One", "Titan One", "Passion One", "League Spartan", "Kanit", "Nunito", "Lato"
        };

        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 64 * 1024 * 1024 };
        public string Directory;
        public Func<string, byte[]> Http;
        public TimeSpan MaxAge = TimeSpan.FromDays(7);

        public FontCatalog()
        {
            Directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClipKnife", "fonts");
            Http = Fetch;
        }

        static byte[] Fetch(string url)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "ClipKnife";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 30000;
            using (var response = request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }

        string PopularCache { get { return Path.Combine(Directory, "popular.json"); } }

        public static string Id(string family)
        {
            return Regex.Replace(family.Trim().ToLowerInvariant(), @"\s+", "-");
        }

        public static bool ValidFamily(string family)
        {
            return !string.IsNullOrEmpty(family) && family.Length <= 60 && Regex.IsMatch(family, @"^[A-Za-z0-9][A-Za-z0-9 ]*$");
        }

        public static List<string> ParsePopular(string text)
        {
            int brace = text.IndexOf('{');
            if (brace < 0) throw new FormatException();
            var root = new JavaScriptSerializer { MaxJsonLength = 64 * 1024 * 1024 }.DeserializeObject(text.Substring(brace)) as IDictionary<string, object>;
            var list = root != null && root.ContainsKey("familyMetadataList") ? root["familyMetadataList"] as IEnumerable : null;
            if (list == null) throw new FormatException();
            var rows = new List<KeyValuePair<int, string>>();
            foreach (var item in list)
            {
                var d = item as IDictionary<string, object>;
                if (d == null || !d.ContainsKey("family") || !d.ContainsKey("popularity")) continue;
                string category = d.ContainsKey("category") ? Convert.ToString(d["category"]) : "";
                if (category == "Symbols" || category == "Monospace") continue;
                string family = Convert.ToString(d["family"]);
                if (!ValidFamily(family)) continue;
                rows.Add(new KeyValuePair<int, string>(Convert.ToInt32(d["popularity"]), family));
            }
            return rows.OrderBy(r => r.Key).Select(r => r.Value).Take(Keep).ToList();
        }

        public bool CacheFresh()
        {
            return File.Exists(PopularCache) && DateTime.UtcNow - File.GetLastWriteTimeUtc(PopularCache) < MaxAge;
        }

        public List<string> Popular(out bool fresh)
        {
            fresh = false;
            try
            {
                if (File.Exists(PopularCache))
                {
                    fresh = CacheFresh();
                    var cached = json.Deserialize<List<string>>(File.ReadAllText(PopularCache, Encoding.UTF8));
                    if (cached != null && cached.Count > 0) return cached.Where(ValidFamily).ToList();
                }
            }
            catch (Exception) { fresh = false; }
            return new List<string>(Builtin);
        }

        public List<string> Refresh(out bool live)
        {
            live = false;
            try
            {
                var list = ParsePopular(Encoding.UTF8.GetString(Http(MetadataUrl)));
                if (list.Count > 0)
                {
                    System.IO.Directory.CreateDirectory(Directory);
                    File.WriteAllText(PopularCache, json.Serialize(list), Encoding.UTF8);
                    live = true;
                    return list;
                }
            }
            catch (Exception logged) { Log.Error("Fonts#1", logged); }
            bool fresh;
            return Popular(out fresh);
        }

        public static int PickWeight(IEnumerable<int> weights)
        {
            var all = weights.Where(w => w > 0).Distinct().ToList();
            if (all.Count == 0) return 0;
            return all.OrderBy(w => Math.Abs(w - 700)).ThenByDescending(w => w).First();
        }

        public static bool ReadVariant(string text, out int weight, out string url)
        {
            weight = 0; url = null;
            var root = new JavaScriptSerializer().DeserializeObject(text) as IDictionary<string, object>;
            var variants = root != null && root.ContainsKey("variants") ? root["variants"] as IDictionary<string, object> : null;
            if (variants == null) return false;
            var usable = new Dictionary<int, string>();
            foreach (var pair in variants)
            {
                int w;
                var styles = pair.Value as IDictionary<string, object>;
                if (!int.TryParse(pair.Key, out w) || styles == null || !styles.ContainsKey("normal")) continue;
                var subsets = styles["normal"] as IDictionary<string, object>;
                if (subsets == null || !subsets.ContainsKey("latin")) continue;
                var files = subsets["latin"] as IDictionary<string, object>;
                var urls = files != null && files.ContainsKey("url") ? files["url"] as IDictionary<string, object> : null;
                if (urls != null && urls.ContainsKey("woff2")) usable[w] = Convert.ToString(urls["woff2"]);
            }
            weight = PickWeight(usable.Keys);
            if (weight == 0) return false;
            url = usable[weight];
            return Uri.IsWellFormedUriString(url, UriKind.Absolute) && url.StartsWith("https://");
        }

        public FontFile Download(string family)
        {
            if (!ValidFamily(family)) throw new UserError("err_option", "font");
            string id = Id(family);
            var existing = Cached().FirstOrDefault(f => Regex.IsMatch(f.File, "^g-" + Regex.Escape(id) + @"-\d+\.woff2$"));
            if (existing != null) return existing;
            int weight; string url;
            try
            {
                if (!ReadVariant(Encoding.UTF8.GetString(Http(ApiUrl + id)), out weight, out url)) throw new UserError("err_font");
                var data = Http(url);
                if (data.Length < 100 || data.Length > 8 * 1024 * 1024) throw new UserError("err_font");
                System.IO.Directory.CreateDirectory(Directory);
                string file = "g-" + id + "-" + weight + ".woff2";
                File.WriteAllBytes(Path.Combine(Directory, file), data);
                return new FontFile { Family = family, File = file, Weight = weight };
            }
            catch (UserError) { throw; }
            catch (Exception e) { throw new UserError("err_font", e.Message); }
        }

        public FontFile Save(string name, byte[] data)
        {
            string ext = Path.GetExtension(name ?? "").ToLowerInvariant();
            if (ext != ".ttf" && ext != ".otf" && ext != ".woff" && ext != ".woff2") throw new UserError("err_font");
            if (data.Length < 100 || data.Length > 20 * 1024 * 1024) throw new UserError("err_font");
            string family = Regex.Replace(Path.GetFileNameWithoutExtension(name), @"[^A-Za-z0-9 ]+", " ").Trim();
            family = Regex.Replace(family, @"\s+", " ");
            if (family.Length == 0) family = "Custom";
            if (family.Length > 40) family = family.Substring(0, 40).Trim();
            string id = Id(family);
            System.IO.Directory.CreateDirectory(Directory);
            string file = "u-" + id + ext;
            File.WriteAllBytes(Path.Combine(Directory, file), data);
            return new FontFile { Family = Title(id), File = file, Weight = 400 };
        }

        public static string Title(string id)
        {
            return Regex.Replace(id, @"(^|-)([a-z0-9])", x => (x.Groups[1].Length > 0 ? " " : "") + x.Groups[2].Value.ToUpperInvariant());
        }

        static readonly Regex Safe = new Regex(@"^[A-Za-z0-9._-]+\.(woff2|woff|ttf|otf)$");

        public List<FontFile> Cached()
        {
            var list = new List<FontFile>();
            if (!System.IO.Directory.Exists(Directory)) return list;
            foreach (var path in System.IO.Directory.GetFiles(Directory))
            {
                string file = Path.GetFileName(path);
                if (!Safe.IsMatch(file)) continue;
                var m = Regex.Match(file, @"^g-(.+)-(\d+)\.woff2$");
                if (m.Success)
                {
                    list.Add(new FontFile { Family = Title(m.Groups[1].Value), File = file, Weight = int.Parse(m.Groups[2].Value) });
                }
                else if (file.StartsWith("u-"))
                    list.Add(new FontFile { Family = Title(Path.GetFileNameWithoutExtension(file).Substring(2)), File = file, Weight = 400 });
            }
            return list.OrderBy(f => f.Family).ToList();
        }

        public string PathOf(string file)
        {
            if (file == null || !Safe.IsMatch(file)) return null;
            string path = Path.Combine(Directory, file);
            return File.Exists(path) ? path : null;
        }
    }

    public static class Resolution
    {
        public static string Label(int width, int height)
        {
            int s = Math.Min(width, height);
            if (s >= 2160) return "4K";
            return s + "p";
        }
    }
}
