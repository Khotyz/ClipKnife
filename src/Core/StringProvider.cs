using System.Collections.Generic;

namespace ClipKnife.Core
{
    public interface IStringProvider
    {
        string Language { get; }
        bool Has(string key);
        IEnumerable<string> Keys { get; }
        string Get(string key, params object[] args);
    }

    public class StringProvider : IStringProvider
    {
        readonly string language;

        public StringProvider(string language) { this.language = Strings.Valid(language); }

        public string Language { get { return language; } }
        public bool Has(string key) { return Strings.Has(key); }
        public IEnumerable<string> Keys { get { return Strings.Keys; } }
        public string Get(string key, params object[] args) { return Strings.Lookup(language, key, args); }
    }
}
