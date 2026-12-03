# Changelog

## [4.0.1] - 2026-12-03

Patch release: the package moved to com.gdf.localization. No code changes.

## [4.0.0] - 2026-12-02

Breaking release: requires `com.gdf.config-import` 4.0.0; the LocalizationSheets API does not change.

### Changed (breaking)

- Requires `com.gdf.config-import` 4.0.0, which requires `com.gdf.config-repository` 3.0.0. The package's own API
  does not change.

### Changed

- README requirements list the versions the package depends on.

## [3.0.1] - 2026-11-30

Patch release: the 3.0.0 changelog section opens with its summary. No code changes.

### Changed

- The 3.0.0 section of this changelog starts with a one-line summary of that release.
- README install examples point to the patch tags.

## [3.0.0] - 2026-11-30

Breaking release: requires `com.gdf.config-import` 3.0.0; the LocalizationSheets API does not change.

### Changed (breaking)

- Requires `com.gdf.config-import` 3.0.0. The package's own API does not change.

## [2.0.0] - 2026-11-29

Breaking release: depends on `com.gdf.config-import` 2.0.0 and its data source contract.

### Changed

- `Reload()` and `Reload(backend)` return an `ImportResult`; `LocalizationImportRunner` runs importers for the menu
  and the new CLI `GDF.LocalizationSheets.Editor.Cli.ReloadAll`.
- `ILocalizationBackend.CanWrite` checks a locale before anything is written.
- Cells are read as displayed in the sheet.
- Keys removed from a sheet are removed from that locale's table.
- Depends on `com.gdf.config-import >= 2.0.0`.

### Fixed

- New keys are saved: the shared key list is marked and saved with the table.
- A failed locale no longer leaves other locales updated; errors are reported instead of "reload complete".
- Entry metadata (comments, smart format and other per-entry data) survives an import.
- Duplicate keys and one locale listed twice are errors; spaces around keys and headers are trimmed.

## [1.0.1] - 2026-11-02

### Changed

- **Breaking:** root namespace renamed from `LocalizationSheets` to `GDF.LocalizationSheets`.
  Consumers must update `using LocalizationSheets;` → `using GDF.LocalizationSheets;`. Alignment
  with the GDF.* namespace discipline across the library family.

## [1.0.0] - 2026-11-02

Initial public release.

- `ILocalizationBackend` bridge for localization storage. Default binding `UnityLocalizationBackend` writes into a Unity Localization `StringTableCollection`; custom backends can target Lean Localization, a game-local service, or a remote CDN.
- `LocalizationSheetsImporter` ScriptableObject: pairs a `com.gdf.config-import` data source with a list of `(LocaleCode, SheetName)` entries. Configurable key / value column names (default `Key` / `Value`).
- Inspector buttons: `Reload` (pulls every locale and writes into the active backend) and `Open in browser` (opens the data source URL in the system browser — zero-OAuth Google Sheets).
- `Tools/GDF/Reload All Localization` menu runs every importer in the project.
- Reuses the existing `com.gdf.config-import` CSV pipeline — public Google Sheets through the `gviz/csv` endpoint, OAuth for private spreadsheets, local `TextAsset`.
- Non-destructive integration: the Unity Localization editor UI, Smart Strings, `LocalizedString` serializable fields, platform-locale selectors — everything remains Unity's. The bridge only populates string tables.
