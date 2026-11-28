using System;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class ReleaseNotesTests
    {
        const string Sample = @"# Changelog

Some intro text that is not a release.

## 2.1.0 - 2027-02-03
- First thing
- Second thing
  that wraps onto a second line

## 2.0.0 - 2026-11-28
- Older thing

## not a version
- ignored
";

        [TestMethod]
        public void Parse_ReadsReleasesNewestFirst()
        {
            var notes = ReleaseNotes.Parse(Sample);

            Assert.AreEqual(2, notes.Count);
            Assert.AreEqual(new Version(2, 1, 0), notes[0].Version);
            Assert.AreEqual(new DateTime(2027, 2, 3), notes[0].Date);
            CollectionAssert.AreEqual(new[] { "First thing", "Second thing that wraps onto a second line" }, notes[0].Items.ToArray());
            Assert.AreEqual(new Version(2, 0, 0), notes[1].Version);
        }

        [TestMethod]
        public void Parse_AcceptsEnDashOrEmDashInHeadings()
        {
            var notes = ReleaseNotes.Parse("## 1.2.3 — 2025-01-02\n- x\n## 1.2.2 – 2025-01-01\n- y");

            Assert.AreEqual(2, notes.Count);
        }

        [TestMethod]
        public void Parse_EmptyText_HasNoReleases()
        {
            Assert.AreEqual(0, ReleaseNotes.Parse("").Count);
        }

        [TestMethod]
        public void FormatForDisplay_ListsEachReleaseWithBullets()
        {
            string text = ReleaseNotes.FormatForDisplay(ReleaseNotes.Parse(Sample));

            StringAssert.Contains(text, "2.1.0  (2027-02-03)");
            StringAssert.Contains(text, "• First thing");
            Assert.IsTrue(text.IndexOf("2.1.0") < text.IndexOf("2.0.0"), "newest first");
        }

        [TestMethod]
        public void EmbeddedChangelog_NewestEntryMatchesTheAssemblyVersion()
        {
            // Guards against bumping one and forgetting the other.
            var notes = ReleaseNotes.LoadEmbedded();
            Version assembly = typeof(ReleaseNotes).Assembly.GetName().Version;

            Assert.IsTrue(notes.Count > 0, "CHANGELOG.md must be embedded and contain at least one release");
            Assert.AreEqual(new Version(assembly.Major, assembly.Minor, assembly.Build), notes[0].Version,
                "Update Properties/AssemblyInfo.cs and CHANGELOG.md together");
        }

        [TestMethod]
        public void CurrentRelease_IsTheNewest()
        {
            Assert.AreEqual(ReleaseNotes.LoadEmbedded()[0].Version, ReleaseNotes.Current.Version);
            StringAssert.StartsWith(ReleaseNotes.Current.Label, "Pictaurus " + ReleaseNotes.Current.Version.ToString(3));
        }
    }
}
