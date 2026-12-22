using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace ClipKnife.Core
{
    public static class Log
    {
        const long MaxBytes = 512 * 1024;
        const int Keep = 5;
        static readonly object gate = new object();
        static string folder;

        public static string Folder
        {
            get { lock (gate) { if (folder == null) folder = Path.Combine(FFmpegSetup.DataDir(), "logs"); return folder; } }
            set { lock (gate) folder = value; }
        }

        public static string CurrentFile { get { return Path.Combine(Folder, "clipknife.log"); } }

        public static void Info(string message) { Write("INFO", message); }
        public static void Warn(string message) { Write("WARN", message); }

        public static void Error(string where, Exception e)
        {
            Write("ERROR", where + ": " + (e == null ? "" : e.GetType().Name + ": " + e.Message + (e.StackTrace == null ? "" : Environment.NewLine + e.StackTrace)));
        }

        public static void Write(string level, string message)
        {
            try
            {
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + level + " " + message + Environment.NewLine;
                Trace.WriteLine(line.TrimEnd());
                lock (gate)
                {
                    string dir = Folder, file = CurrentFile;
                    Directory.CreateDirectory(dir);
                    if (File.Exists(file) && new FileInfo(file).Length > MaxBytes) Rotate(file);
                    File.AppendAllText(file, line, new UTF8Encoding(false));
                }
            }
            catch (Exception) { }
        }

        static void Rotate(string file)
        {
            string last = file + "." + Keep;
            if (File.Exists(last)) File.Delete(last);
            for (int i = Keep - 1; i >= 1; i--)
                if (File.Exists(file + "." + i)) File.Move(file + "." + i, file + "." + (i + 1));
            File.Move(file, file + ".1");
        }

        public static void Open()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                if (!File.Exists(CurrentFile)) File.WriteAllText(CurrentFile, "");
                Process.Start("explorer.exe", "/select,\"" + CurrentFile + "\"");
            }
            catch (Exception e) { Error("Log.Open", e); }
        }
    }
}
