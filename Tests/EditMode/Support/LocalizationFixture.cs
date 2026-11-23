using System.Collections.Generic;
using System.IO;
using GDF.LocalizationSheets.Editor;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace GDF.LocalizationSheets.Tests.EditMode
{
    /// <summary>
    /// A real string table collection with "en" and "ru" tables in a temporary folder, an importer over a
    /// <see cref="FakeLocaleSource"/>, and full cleanup: the project's active localization settings and the
    /// Addressables groups and labels that Unity Localization adds for new locales and tables.
    /// </summary>
    internal sealed class LocalizationFixture
    {
        internal const string FOLDER = "Assets/__LocalizationSheetsTemp";

        private const string LOCALIZATION_CONFIG = "com.unity.localization.settings";

        private readonly LocalizationSettings _previousSettings;
        private readonly List<Locale> _locales = new();
        private readonly HashSet<string> _groupsBefore = new();
        private readonly HashSet<string> _labelsBefore = new();

        internal LocalizationFixture()
        {
            if (!AssetDatabase.IsValidFolder(FOLDER))
                AssetDatabase.CreateFolder("Assets", "__LocalizationSheetsTemp");

            AddressableAssetSettings addressables = AddressableAssetSettingsDefaultObject.Settings;
            if (addressables != null)
            {
                foreach (AddressableAssetGroup group in addressables.groups)
                    if (group != null)
                        _groupsBefore.Add(group.Name);

                _labelsBefore.UnionWith(addressables.GetLabels());
            }

            _previousSettings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (_previousSettings == null)
            {
                LocalizationSettings settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, FOLDER + "/LocalizationSettings.asset");
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }

            foreach (string code in new[] { "en", "ru" })
            {
                Locale locale = Locale.CreateLocale(code);
                AssetDatabase.CreateAsset(locale, $"{FOLDER}/Locale_{code}.asset");
                LocalizationEditorSettings.AddLocale(locale);
                _locales.Add(locale);
            }

            Collection = LocalizationEditorSettings.CreateStringTableCollection("CiStrings", FOLDER, _locales);
            AssetDatabase.SaveAssets();

            Source = ScriptableObject.CreateInstance<FakeLocaleSource>();
            Importer = ScriptableObject.CreateInstance<LocalizationSheetsImporter>();
            SerializedObject so = new(Importer);
            so.FindProperty("_dataSourceAsset").objectReferenceValue = Source;
            so.FindProperty("_collection").objectReferenceValue = Collection;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal StringTableCollection Collection { get; }

        internal FakeLocaleSource Source { get; }

        internal LocalizationSheetsImporter Importer { get; }

        internal StringTable Table(string code) => (StringTable)Collection.GetTable(new LocaleIdentifier(code));

        internal void AddLocale(string code, string sheetName)
        {
            SerializedObject so = new(Importer);
            SerializedProperty locales = so.FindProperty("_locales");
            locales.arraySize++;
            SerializedProperty entry = locales.GetArrayElementAtIndex(locales.arraySize - 1);
            entry.FindPropertyRelative("LocaleCode").stringValue = code;
            entry.FindPropertyRelative("SheetName").stringValue = sheetName;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal string SharedDataFileText() => File.ReadAllText(AssetDatabase.GetAssetPath(Collection.SharedData));

        internal void Dispose()
        {
            Object.DestroyImmediate(Importer);
            Object.DestroyImmediate(Source);
            foreach (Locale locale in _locales)
                LocalizationEditorSettings.RemoveLocale(locale);

            if (_previousSettings == null)
            {
                LocalizationEditorSettings.ActiveLocalizationSettings = null;
                EditorBuildSettings.RemoveConfigObject(LOCALIZATION_CONFIG);
            }

            AddressableAssetSettings addressables = AddressableAssetSettingsDefaultObject.Settings;
            if (addressables != null)
            {
                foreach (AddressableAssetGroup group in new List<AddressableAssetGroup>(addressables.groups))
                    if (group != null && !_groupsBefore.Contains(group.Name))
                        addressables.RemoveGroup(group);

                foreach (string label in addressables.GetLabels())
                    if (!_labelsBefore.Contains(label))
                        addressables.RemoveLabel(label);
            }

            AssetDatabase.DeleteAsset(FOLDER);
            AssetDatabase.SaveAssets();
        }
    }
}
