using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace ClipKnife.Core
{
    public static class JsonFile
    {
        public static T Read<T>(string file) where T : class, new()
        {
            try
            {
                if (File.Exists(file)) return new JavaScriptSerializer().Deserialize<T>(File.ReadAllText(file, Encoding.UTF8)) ?? new T();
            }
            catch (Exception logged) { Log.Error("JsonFile#1", logged); }
            return new T();
        }

        public static bool Write(string file, object value)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                string temp = file + ".tmp";
                File.WriteAllText(temp, new JavaScriptSerializer().Serialize(value), new UTF8Encoding(false));
                if (File.Exists(file)) File.Replace(temp, file, null);
                else File.Move(temp, file);
                return true;
            }
            catch (Exception) { return false; }
        }
    }
}
