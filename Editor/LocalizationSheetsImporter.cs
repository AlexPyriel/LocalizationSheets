using System;
using System.Collections.Generic;
using GDF.ConfigImport;
using UnityEditor.Localization;
using UnityEngine;

namespace GDF.LocalizationSheets.Editor
{
    /// <summary>
    /// ScriptableObject importer that pulls translation sheets through a GDF ConfigImport data source and writes
    /// them into any <see cref="ILocalizationBackend"/>. Default binding targets a Unity Localization
    /// <see cref="StringTableCollection"/> through <see cref="UnityLocalizationBackend"/>.
    /// </summary>
    /// <remarks>
    /// Cells are read as displayed in the sheet (<see cref="ECellValues.Formatted"/>), so "50%" stays "50%". Every
    /// locale is read and checked first; nothing is written unless all of them pass.
    /// </remarks>
    [CreateAssetMenu(menuName = "GDF/Localization/Localization Sheets Importer", fileName = "LocalizationSheetsImporter", order = 0)]
    public sealed class LocalizationSheetsImporter : ScriptableObject
    {
        private const string DEFAULT_KEY_COLUMN = "Key";
        private const string DEFAULT_VALUE_COLUMN = "Value";

        [SerializeField]
        [SerializeReference]
        [Tooltip("Pluggable data source (Google Sheets public, OAuth, or local CSV files). Assign a ScriptableObject implementing GDF.ConfigImport.IDataSource.")]
        private ScriptableObject _dataSourceAsset;

        [SerializeField]
        [Tooltip("Unity Localization string-table collection that receives the imported entries.")]
        private StringTableCollection _collection;

        [SerializeField]
        [Tooltip("Sheets to import. One per locale.")]
        private List<LocaleSheet> _locales = new List<LocaleSheet>();

        [SerializeField]
        [Tooltip("Column holding the localization key. Default 'Key'.")]
        private string _keyColumnName = DEFAULT_KEY_COLUMN;

        [SerializeField]
        [Tooltip("Column holding the localized text. Default 'Value'.")]
        private string _valueColumnName = DEFAULT_VALUE_COLUMN;

        /// <summary>Data source.</summary>
        public IDataSource DataSource => _dataSourceAsset as IDataSource;

        /// <summary>Target Unity Localization collection.</summary>
        public StringTableCollection Collection => _collection;

        /// <summary>Locale sheets configured on this importer.</summary>
        public IReadOnlyList<LocaleSheet> Locales => _locales;

        /// <summary>Key column name.</summary>
        public string KeyColumnName => string.IsNullOrWhiteSpace(_keyColumnName) ? DEFAULT_KEY_COLUMN : _keyColumnName.Trim();

        /// <summary>Value column name.</summary>
        public string ValueColumnName => string.IsNullOrWhiteSpace(_valueColumnName) ? DEFAULT_VALUE_COLUMN : _valueColumnName.Trim();

        /// <summary>Imports every locale into the configured collection, or nothing when any locale fails.</summary>
        /// <returns>The outcome; on failure nothing was written.</returns>
        public ImportResult Reload() => LocalizationImportRunner.ReloadAll(new[] { this });

        /// <summary>Imports every locale into a custom backend (Lean Localization, custom service, …), or nothing when any locale fails.</summary>
        /// <param name="backend">Backend that receives the locales.</param>
        /// <returns>The outcome; on failure nothing was written.</returns>
        public ImportResult Reload(ILocalizationBackend backend)
        {
            ImportResult result = ImportResult.Empty();
            List<PreparedLocale> prepared = Prepare(backend, result.Errors);
            return LocalizationImportRunner.Write(prepared, result);
        }

        /// <summary>Backend for the configured collection, or <see langword="null"/> when none is set.</summary>
        internal ILocalizationBackend DefaultBackend() => _collection != null ? new UnityLocalizationBackend(_collection) : null;

        /// <summary>Reads and checks every locale without writing anything.</summary>
        internal List<PreparedLocale> Prepare(ILocalizationBackend backend, List<string> errors)
        {
            List<PreparedLocale> prepared = new List<PreparedLocale>();
            if (backend == null)
            {
                errors.Add($"'{name}' has no string table collection assigned.");
                return prepared;
            }

            IDataSource source = DataSource;
            if (source == null)
            {
                errors.Add($"'{name}' has no data source assigned.");
                return prepared;
            }

            if (_locales.Count == 0)
            {
                errors.Add($"'{name}' has no locale sheets.");
                return prepared;
            }

            HashSet<string> codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (LocaleSheet locale in _locales)
            {
                string code = locale.LocaleCode?.Trim();
                string label = $"{name} / {code} / {locale.SheetName}";
                if (string.IsNullOrEmpty(code))
                {
                    errors.Add($"'{name}': an entry has an empty locale code.");
                    continue;
                }

                if (!codes.Add(code))
                {
                    errors.Add($"{label}: locale '{code}' is listed twice; the second sheet would erase the first.");
                    continue;
                }

                if (!backend.CanWrite(code, out string backendError))
                {
                    errors.Add($"{label}: {backendError}");
                    continue;
                }

                if (!source.TryFetch(locale.SheetName, ECellValues.Formatted, out List<List<string>> rows, out string fetchError))
                {
                    errors.Add($"{label}: {fetchError}");
                    continue;
                }

                Dictionary<string, string> entries = ReadEntries(label, rows, errors);
                if (entries != null)
                    prepared.Add(new PreparedLocale(backend, code, entries));
            }

            return prepared;
        }

        private Dictionary<string, string> ReadEntries(string label, List<List<string>> rows, List<string> errors)
        {
            if (rows == null || rows.Count == 0)
            {
                errors.Add($"{label}: the sheet is empty, there is no header row.");
                return null;
            }

            int errorsBefore = errors.Count;
            List<string> header = rows[0];
            int keyIndex = header.FindIndex(cell => (cell ?? string.Empty).Trim() == KeyColumnName);
            int valueIndex = header.FindIndex(cell => (cell ?? string.Empty).Trim() == ValueColumnName);
            if (keyIndex < 0 || valueIndex < 0)
            {
                errors.Add($"{label}: the header must contain '{KeyColumnName}' and '{ValueColumnName}'. Headers: {string.Join(", ", header)}.");
                return null;
            }

            Dictionary<string, string> entries = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, int> keyRows = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int r = 1; r < rows.Count; r++)
            {
                List<string> row = rows[r];
                if (row.TrueForAll(string.IsNullOrWhiteSpace))
                    continue;

                int sheetRow = r + 1;
                string key = (keyIndex < row.Count ? row[keyIndex] : string.Empty)?.Trim();
                if (string.IsNullOrEmpty(key))
                {
                    errors.Add($"{label} row {sheetRow}: the key cell is empty.");
                    continue;
                }

                if (keyRows.TryGetValue(key, out int firstRow))
                {
                    errors.Add($"{label} row {sheetRow}: key '{key}' already appears on row {firstRow}.");
                    continue;
                }

                keyRows[key] = sheetRow;
                entries[key] = valueIndex < row.Count ? row[valueIndex] ?? string.Empty : string.Empty;
            }

            if (entries.Count == 0 && errors.Count == errorsBefore)
                errors.Add($"{label}: the sheet has no rows.");

            return errors.Count == errorsBefore ? entries : null;
        }

        /// <summary>Per-locale sheet entry.</summary>
        [Serializable]
        public struct LocaleSheet
        {
            /// <summary>Locale code; must match a Locale registered in the Localization settings.</summary>
            [Tooltip("ISO 639-1 (optionally with region, e.g. 'en', 'en-US', 'ru'). Must match a Locale registered under Edit -> Project Settings -> Localization.")]
            public string LocaleCode;

            /// <summary>Sheet name passed to the data source; for Google Sheets the tab name.</summary>
            [Tooltip("Sheet identifier passed to the data source. For Google Sheets — tab name.")]
            public string SheetName;
        }
    }
}
