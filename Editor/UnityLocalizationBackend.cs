using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace GDF.LocalizationSheets.Editor
{
    /// <summary>
    /// Default <see cref="ILocalizationBackend"/>: writes entries into a Unity Localization
    /// <c>StringTableCollection</c>. One collection carries every locale; the backend picks (or creates) the
    /// <c>StringTable</c> matching the locale code. Entries are updated in place, so their metadata (comments, smart
    /// format and other per-entry data) survives an import; the shared key list is saved together with the table.
    /// </summary>
    public sealed class UnityLocalizationBackend : ILocalizationBackend
    {
        private readonly StringTableCollection _collection;

        /// <summary>Creates a backend bound to a specific <see cref="StringTableCollection"/> asset.</summary>
        /// <param name="collection">Target collection. Must be non-null.</param>
        public UnityLocalizationBackend(StringTableCollection collection)
        {
            _collection = collection != null ? collection : throw new ArgumentNullException(nameof(collection));
        }

        /// <inheritdoc />
        public string Name => $"UnityLocalization({_collection.name})";

        /// <inheritdoc />
        public bool CanWrite(string localeCode, out string error)
        {
            if (FindTable(localeCode) != null || FindLocale(localeCode) != null)
            {
                error = null;
                return true;
            }

            error = $"Locale '{localeCode}' is not registered in the Localization settings. Add it via Edit -> Project Settings -> Localization first.";
            return false;
        }

        /// <inheritdoc />
        public void Write(string localeCode, IReadOnlyDictionary<string, string> entries)
        {
            StringTable table = FindTable(localeCode);
            if (table == null)
            {
                Locale locale = FindLocale(localeCode) ?? throw new InvalidOperationException($"Locale '{localeCode}' is not registered.");
                _collection.AddNewTable(locale.Identifier);
                table = (StringTable)_collection.GetTable(locale.Identifier);
            }

            List<string> removed = new List<string>();
            foreach (StringTableEntry existing in table.Values)
            {
                if (existing.Key != null && !entries.ContainsKey(existing.Key))
                    removed.Add(existing.Key);
            }

            foreach (string key in removed)
                table.RemoveEntry(key);

            foreach (KeyValuePair<string, string> entry in entries)
            {
                StringTableEntry current = table.GetEntry(entry.Key);
                if (current != null)
                    current.Value = entry.Value ?? string.Empty;
                else
                    table.AddEntry(entry.Key, entry.Value ?? string.Empty);
            }

            // A new key lives in the shared data; without marking it the key is lost on the next editor restart.
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(table.SharedData);
            EditorUtility.SetDirty(_collection);
            AssetDatabase.SaveAssetIfDirty(table);
            AssetDatabase.SaveAssetIfDirty(table.SharedData);
            AssetDatabase.SaveAssetIfDirty(_collection);
        }

        private StringTable FindTable(string localeCode)
        {
            foreach (StringTable table in _collection.StringTables)
            {
                if (table != null && string.Equals(table.LocaleIdentifier.Code, localeCode, StringComparison.OrdinalIgnoreCase))
                    return table;
            }

            return null;
        }

        private static Locale FindLocale(string localeCode)
        {
            foreach (Locale locale in LocalizationEditorSettings.GetLocales())
            {
                if (string.Equals(locale.Identifier.Code, localeCode, StringComparison.OrdinalIgnoreCase))
                    return locale;
            }

            return null;
        }
    }
}
