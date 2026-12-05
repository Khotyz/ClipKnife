using System;
using System.Collections.Generic;
using System.IO;

namespace ClipKnife.Core
{
    public class HistoryEntry
    {
        public string Timestamp { get; set; }
        public string Tool { get; set; }
        public List<string> Inputs { get; set; }
        public string Output { get; set; }
        public long Size { get; set; }
        public double Duration { get; set; }
        public bool Success { get; set; }
        public string Error { get; set; }
        public JobSpec Spec { get; set; }
    }

    public class History
    {
        public const int Limit = 50;
        readonly string file;
        public List<HistoryEntry> Entries { get; private set; }

        public History(string folder)
        {
            file = Path.Combine(folder, "clipknife.history.json");
            Reload();
        }

        public void Reload()
        {
            Entries = JsonFile.Read<List<HistoryEntry>>(file);
            Entries.RemoveAll(e => e == null || e.Spec == null);
        }

        public void Add(JobSpec spec, long size, double seconds, bool success, string error)
        {
            Reload();
            Entries.Insert(0, new HistoryEntry
            {
                Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
                Tool = spec.Tool,
                Inputs = new List<string>(spec.Inputs),
                Output = spec.Output,
                Size = size,
                Duration = Math.Round(seconds, 1),
                Success = success,
                Error = error ?? "",
                Spec = spec
            });
            if (Entries.Count > Limit) Entries.RemoveRange(Limit, Entries.Count - Limit);
            JsonFile.Write(file, Entries);
        }

        public void Clear()
        {
            Entries.Clear();
            JsonFile.Write(file, Entries);
        }
    }
}
