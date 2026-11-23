using System.Collections.Generic;

namespace GDF.LocalizationSheets.Editor
{
    /// <summary>A locale sheet that was read and checked and waits to be written.</summary>
    internal sealed class PreparedLocale
    {
        internal PreparedLocale(ILocalizationBackend backend, string localeCode, Dictionary<string, string> entries)
        {
            Backend = backend;
            LocaleCode = localeCode;
            Entries = entries;
        }

        internal ILocalizationBackend Backend { get; }

        internal string LocaleCode { get; }

        internal Dictionary<string, string> Entries { get; }
    }
}
