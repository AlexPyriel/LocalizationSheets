using System.Collections.Generic;
using GDF.ConfigImport;
using UnityEngine;

namespace GDF.LocalizationSheets.Tests.EditMode
{
    /// <summary>In-memory data source: sheet name to CSV text; an unknown sheet fails like a missing tab.</summary>
    internal sealed class FakeLocaleSource : ScriptableObject, IDataSource
    {
        private readonly Dictionary<string, string> _sheets = new();

        internal ECellValues LastRequested { get; private set; }

        internal void Set(string sheetName, string csv) => _sheets[sheetName] = csv;

        public string Describe() => "FakeLocaleSource";

        public string GetBrowseUrl() => null;

        public bool TryFetch(string sheetName, ECellValues values, out List<List<string>> rows, out string error)
        {
            LastRequested = values;
            if (_sheets.TryGetValue(sheetName ?? string.Empty, out string csv))
                return CsvParser.TryParse(csv, out rows, out error);

            rows = null;
            error = $"Unknown sheet '{sheetName}'.";
            return false;
        }
    }
}
