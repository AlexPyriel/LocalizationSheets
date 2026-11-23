using System.Collections.Generic;
using GDF.ConfigImport;
using UnityEditor;
using UnityEngine;

namespace GDF.LocalizationSheets.Editor
{
    /// <summary>
    /// Runs <see cref="LocalizationSheetsImporter"/> assets as one unit: every locale of every importer is read and
    /// checked first, and nothing is written unless the whole run has no errors. Used by the inspector, the menu
    /// and the batch-mode CLI.
    /// </summary>
    public static class LocalizationImportRunner
    {
        /// <summary>Finds every <see cref="LocalizationSheetsImporter"/> asset in the project.</summary>
        /// <returns>Importers in asset database order.</returns>
        public static List<LocalizationSheetsImporter> FindImporters()
        {
            List<LocalizationSheetsImporter> importers = new List<LocalizationSheetsImporter>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(LocalizationSheetsImporter)}"))
            {
                LocalizationSheetsImporter importer = AssetDatabase.LoadAssetAtPath<LocalizationSheetsImporter>(AssetDatabase.GUIDToAssetPath(guid));
                if (importer != null)
                    importers.Add(importer);
            }

            return importers;
        }

        /// <summary>Imports every importer in the project as one run.</summary>
        /// <returns>The outcome; on failure nothing was written.</returns>
        public static ImportResult ReloadAll() => ReloadAll(FindImporters());

        /// <summary>
        /// Imports the given importers into their collections as one run. No importers, one locale of one collection
        /// filled by two importers, or any locale error fails the run and writes nothing.
        /// </summary>
        /// <param name="importers">Importers to run.</param>
        /// <returns>The outcome; on failure nothing was written.</returns>
        public static ImportResult ReloadAll(IReadOnlyList<LocalizationSheetsImporter> importers)
        {
            ImportResult result = ImportResult.Empty();
            if (importers == null || importers.Count == 0)
            {
                result.Errors.Add("No LocalizationSheetsImporter assets were found.");
                result.Success = false;
                return result;
            }

            Dictionary<string, string> owners = new Dictionary<string, string>();
            foreach (LocalizationSheetsImporter importer in importers)
            {
                if (importer == null || importer.Collection == null)
                    continue;

                HashSet<string> own = new HashSet<string>();
                foreach (LocalizationSheetsImporter.LocaleSheet locale in importer.Locales)
                {
                    string code = locale.LocaleCode?.Trim().ToLowerInvariant();
                    if (string.IsNullOrEmpty(code) || !own.Add(code))
                        continue;

                    string slot = AssetDatabase.GetAssetPath(importer.Collection) + "|" + importer.Collection.GetInstanceID() + "|" + code;
                    if (owners.TryGetValue(slot, out string first))
                        result.Errors.Add($"Locale '{code}' of '{importer.Collection.name}' is filled by both '{first}' and '{importer.name}'.");
                    else
                        owners[slot] = importer.name;
                }
            }

            List<PreparedLocale> prepared = new List<PreparedLocale>();
            if (result.Errors.Count == 0)
            {
                foreach (LocalizationSheetsImporter importer in importers)
                    if (importer != null)
                        prepared.AddRange(importer.Prepare(importer.DefaultBackend(), result.Errors));
            }

            return Write(prepared, result);
        }

        /// <summary>Writes prepared locales when the result has no errors.</summary>
        internal static ImportResult Write(List<PreparedLocale> prepared, ImportResult result)
        {
            if (result.Errors.Count > 0)
            {
                result.Success = false;
                return result;
            }

            foreach (PreparedLocale locale in prepared)
            {
                locale.Backend.Write(locale.LocaleCode, locale.Entries);
                result.RowsImported += locale.Entries.Count;
            }

            result.Success = true;
            return result;
        }

        /// <summary>Logs a result: one error line per problem and a summary.</summary>
        /// <param name="prefix">Log prefix.</param>
        /// <param name="result">Result to log.</param>
        public static void Log(string prefix, ImportResult result)
        {
            foreach (string error in result.Errors)
                Debug.LogError($"{prefix} {error}");

            string summary = $"{prefix} {(result.Success ? "Imported" : "Failed, nothing written")} — entries={result.RowsImported}, errors={result.Errors.Count}.";
            if (result.Success)
                Debug.Log(summary);
            else
                Debug.LogError(summary);
        }
    }
}
