using UnityEditor;

namespace GDF.LocalizationSheets.Editor
{
    /// <summary>
    /// Runs every <see cref="LocalizationSheetsImporter"/> asset as one import. Convenient for designers refreshing
    /// the whole translation set after editing the sheets.
    /// </summary>
    public static class ReloadAllLocalizationMenu
    {
        private const string MENU_PATH = "Tools/GDF/Reload All Localization";

        [MenuItem(MENU_PATH)]
        private static void ReloadAll()
        {
            LocalizationImportRunner.Log("[LocalizationSheets]", LocalizationImportRunner.ReloadAll());
        }
    }
}
