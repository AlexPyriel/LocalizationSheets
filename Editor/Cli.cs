using GDF.ConfigImport;
using UnityEditor;

namespace GDF.LocalizationSheets.Editor
{
    /// <summary>
    /// Batch-mode entry point. Call with
    /// <c>unity -batchmode -quit -executeMethod GDF.LocalizationSheets.Editor.Cli.ReloadAll</c>; the process exits with
    /// code 1 unless every translation importer succeeded.
    /// </summary>
    public static class Cli
    {
        /// <summary>Imports every translation importer in the project and exits with 0 on success, 1 otherwise.</summary>
        public static void ReloadAll()
        {
            ImportResult result = LocalizationImportRunner.ReloadAll();
            LocalizationImportRunner.Log("[LocalizationSheets.Cli]", result);
            EditorApplication.Exit(result.Success ? 0 : 1);
        }
    }
}
