using NUnit.Framework;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;

namespace GDF.LocalizationSheets.Tests.EditMode
{
    /// <summary>Regression tests for the translation import audit (LS-01..03) and the shared import rules (CI-08, 15, 18).</summary>
    public sealed class LocalizationImportAuditTests
    {
        private LocalizationFixture _fixture;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            _fixture = new LocalizationFixture();
        }

        [TearDown]
        public void TearDown() => _fixture.Dispose();

        // LS-01
        [Test]
        public void NewKey_IsSavedToDisk()
        {
            _fixture.Source.Set("en", "Key,Value\nbrand_new_key,Hello");
            _fixture.AddLocale("en", "en");

            _fixture.Importer.Reload();

            Assert.That(_fixture.SharedDataFileText(), Does.Contain("brand_new_key"));
        }

        // LS-02
        [Test]
        public void OneBrokenLanguage_WritesNoLanguage()
        {
            _fixture.Table("en").AddEntry("hello", "Old");
            _fixture.Source.Set("en", "Key,Value\nhello,New");
            _fixture.AddLocale("en", "en");
            _fixture.AddLocale("ru", "missing_tab");

            _fixture.Importer.Reload();

            Assert.That(_fixture.Table("en").GetEntry("hello").Value, Is.EqualTo("Old"));
        }

        // LS-03
        [Test]
        public void EntryMetadata_SurvivesTheImport()
        {
            StringTableEntry entry = _fixture.Table("en").AddEntry("hello", "Old");
            entry.AddMetadata(new Comment { CommentText = "Shown on the title screen" });
            _fixture.Source.Set("en", "Key,Value\nhello,New");
            _fixture.AddLocale("en", "en");

            _fixture.Importer.Reload();

            StringTableEntry updated = _fixture.Table("en").GetEntry("hello");
            Assert.That(updated.Value, Is.EqualTo("New"));
            Assert.That(updated.GetMetadata<Comment>()?.CommentText, Is.EqualTo("Shown on the title screen"));
        }

        // CI-08
        [Test]
        public void DuplicateKey_WritesNothing()
        {
            _fixture.Table("en").AddEntry("hello", "Old");
            _fixture.Source.Set("en", "Key,Value\nhello,One\nhello,Two");
            _fixture.AddLocale("en", "en");

            _fixture.Importer.Reload();

            Assert.That(_fixture.Table("en").GetEntry("hello").Value, Is.EqualTo("Old"));
        }

        // CI-15
        [Test]
        public void SpacesAroundKeysAndHeaders_AreTrimmed()
        {
            _fixture.Source.Set("en", " Key , Value \n hello ,Hi");
            _fixture.AddLocale("en", "en");

            _fixture.Importer.Reload();

            Assert.That(_fixture.Table("en").GetEntry("hello")?.Value, Is.EqualTo("Hi"));
        }

        // CI-18
        [Test]
        public void TwoSheetsForOneLanguage_WriteNothing()
        {
            _fixture.Table("en").AddEntry("hello", "Old");
            _fixture.Source.Set("en", "Key,Value\nhello,One");
            _fixture.Source.Set("en_extra", "Key,Value\nbye,Two");
            _fixture.AddLocale("en", "en");
            _fixture.AddLocale("en", "en_extra");

            _fixture.Importer.Reload();

            Assert.That(_fixture.Table("en").GetEntry("hello").Value, Is.EqualTo("Old"));
            Assert.That(_fixture.Table("en").GetEntry("bye"), Is.Null);
        }
    }
}
