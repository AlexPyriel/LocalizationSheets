# GDF Localization Sheets

> **Moved:** replaced by [`com.gdf.localization`](https://github.com/AlexPyriel/Localization), which imports one tab with
> a column per language and adds the runtime. This package gets no new features; see
> [Moving from com.gdf.localization-sheets](https://github.com/AlexPyriel/Localization#moving-from-comgdflocalization-sheets).

Bridge between a Google Sheets or CSV data source and a localization backend. Default binding
reads a Google Sheet through a `com.gdf.config-import` data source and writes it into a
Unity Localization `StringTableCollection`. Backends are pluggable — Lean Localization, a
custom game service, or a remote CDN can be used instead by implementing one small interface.

Package name: `com.gdf.localization-sheets`
Assembly name: `GDF.LocalizationSheets`

## Features

- `ILocalizationBackend` bridge interface: checks a locale before writing, then writes `(key -> value)` pairs for it.
- `UnityLocalizationBackend` default: updates entries of a Unity Localization `StringTableCollection` in place, so comments
  and other entry metadata survive; adds new keys and saves the shared key list with the table; removes keys that left
  the sheet; creates missing `StringTable`s for registered locales.
- `LocalizationSheetsImporter` pairs a `com.gdf.config-import` data source with `(LocaleCode, SheetName)` entries.
  Configurable key / value column names (default `Key` / `Value`).
- All languages or none: every locale is read and checked first; on any error (missing tab, unregistered locale, empty or
  duplicate key, one locale listed twice) nothing is written.
- Text arrives as the sheet shows it (`50%` stays `50%`). Keys and headers are trimmed.
- Inspector `Reload` and `Open in browser` buttons; `Tools/GDF/Reload All Localization` runs every importer as one
  import; a batch-mode CLI exits with 1 on any error.

## Requirements

- Unity `6000.0+`
- `com.gdf.config-import` `4.0.0+` (the Google Sheets / CSV data sources)
- `com.unity.localization` `1.5.5+` (the default backend target)

## Installation (UPM via Git)

Add the package and its git-hosted dependencies to `Packages/manifest.json`. Package Manager reads only version
numbers from a package's own `dependencies`, so it cannot fetch git-hosted ones by itself; skip lines the project
already has:

```json
"com.gdf.localization-sheets": "https://github.com/AlexPyriel/LocalizationSheets.git#v4.0.0",
"com.gdf.config-import": "https://github.com/AlexPyriel/ConfigImport.git#v4.0.0",
"com.gdf.config-repository": "https://github.com/AlexPyriel/ConfigRepository.git#v3.0.0"
```

`AYellowpaper.SerializedCollections` is required as well: see the `com.gdf.config-repository` README.

For development tracking (not recommended for production), use `#main` instead of a tag.

You can also install it from Unity Package Manager:

- `Window -> Package Manager -> + -> Add package from git URL...`
- `https://github.com/AlexPyriel/LocalizationSheets.git#v4.0.0`

## Usage

### 1. Prepare Unity Localization

Open `Edit -> Project Settings -> Localization` and either create a `LocalizationSettings`
asset or let the first interaction create one. Register the locales you need (`en`, `ru`, …).
Create a `StringTableCollection` from `Window -> Asset Management -> Localization Tables`
(`Table Collection Name` can be anything — e.g. `UI`).

### 2. Create a Google Sheet

A single spreadsheet with one tab per locale. First row = header. Columns = at least `Key`
and `Value`. For `GoogleSheetsDataSource` share it with `Anyone with the link - Viewer` and set the API key on the
data source (see `com.gdf.config-import`); for a private sheet use `GoogleSheetsOAuthDataSource`.

Example `en` tab:

| Key | Value |
|---|---|
| menu.play | Play |
| menu.settings | Settings |

### 3. Author the importer

`Create -> GDF -> Localization -> Localization Sheets Importer`. Fill in:

- `Data Source Asset`: a `GoogleSheetsDataSource` asset configured with your spreadsheet id.
- `Collection`: the `StringTableCollection` from step 1.
- `Locales`: one entry per `(LocaleCode, SheetName)` pair (`en` -> `en`, `ru` -> `ru`, …).
- `Key Column Name` / `Value Column Name`: defaults are `Key` / `Value`.

Click `Reload` — the string tables fill in, or nothing changes and every problem is logged. Click `Open in browser` to
inspect the sheet. From CI:

```bash
unity -batchmode -quit -executeMethod GDF.LocalizationSheets.Editor.Cli.ReloadAll
```

### 4. Use Unity Localization in game code

Everything downstream stays Unity Localization:

```csharp
using UnityEngine.Localization;

LocalizedString greeting = new LocalizedString(tableReference: "UI", entryReference: "menu.play");
string resolved = greeting.GetLocalizedString();
```

### 5. Custom backend

Target Lean Localization or a game-local service by implementing `GDF.LocalizationSheets.ILocalizationBackend`
(`CanWrite` and `Write`) and calling `importer.Reload(myBackend)`, which returns an `ImportResult`. The default
`Reload()` keeps using `UnityLocalizationBackend`.

## Assembly Definition Notes

Two assemblies:

- `GDF.LocalizationSheets` (runtime, platform-independent) — exposes `ILocalizationBackend` for
  code that chooses to receive localization strings at runtime through a custom backend.
- `GDF.LocalizationSheets.Editor` (editor-only) — holds the importer, the Unity Localization
  backend and the inspector tooling. Depends on `GDF.ConfigImport.Editor` and `Unity.Localization.Editor`.

## License

MIT. See `LICENSE.md`.
