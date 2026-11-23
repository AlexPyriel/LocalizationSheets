using System.Collections.Generic;

namespace GDF.LocalizationSheets
{
    /// <summary>
    /// Target storage for localization strings pulled from an external source (Google Sheets, CSV).
    /// The default binding writes into Unity Localization <c>StringTable</c>s; custom implementations
    /// can target other systems (Lean Localization, a game-local service, remote CDN).
    /// </summary>
    public interface ILocalizationBackend
    {
        /// <summary>Backend name shown in logs and inspector feedback.</summary>
        public string Name { get; }

        /// <summary>
        /// Checks, before anything is written, that the backend can store the locale. The importer writes only
        /// when every locale passes.
        /// </summary>
        /// <param name="localeCode">ISO 639-1 (optionally with region, e.g. "en", "en-US", "ru").</param>
        /// <param name="error">Why the locale cannot be stored; <see langword="null"/> when it can.</param>
        /// <returns><see langword="true"/> when <see cref="Write"/> will accept the locale.</returns>
        public bool CanWrite(string localeCode, out string error);

        /// <summary>
        /// Writes the complete content of one locale: existing keys get the new text, new keys are added, keys
        /// missing from the batch are removed from the locale.
        /// </summary>
        /// <param name="localeCode">ISO 639-1 (optionally with region, e.g. "en", "en-US", "ru").</param>
        /// <param name="entries">Key -> text pairs to persist for this locale.</param>
        public void Write(string localeCode, IReadOnlyDictionary<string, string> entries);
    }
}
