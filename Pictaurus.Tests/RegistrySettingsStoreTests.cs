using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;

namespace Pictaurus.Tests
{
    /// <summary>Uses a throwaway HKCU key, deleted after each test. Never touches real settings.</summary>
    [TestClass]
    public class RegistrySettingsStoreTests
    {
        string _keyPath;
        RegistrySettingsStore _store;

        [TestInitialize]
        public void Setup()
        {
            _keyPath = @"Software\Pictaurus.Tests-" + Guid.NewGuid();
            _store = new RegistrySettingsStore(_keyPath);
        }

        [TestCleanup]
        public void Cleanup()
        {
            Registry.CurrentUser.DeleteSubKeyTree(_keyPath, false);
        }

        [TestMethod]
        public void LoadFolders_NothingSaved_DefaultsToMyPictures()
        {
            CollectionAssert.AreEqual(
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) },
                _store.LoadFolders().ToArray());
        }

        [TestMethod]
        public void Folders_RoundTrip()
        {
            _store.SaveFolders(new[] { @"C:\Pics", @"\\nas\photos" });

            CollectionAssert.AreEqual(new[] { @"C:\Pics", @"\\nas\photos" }, _store.LoadFolders().ToArray());
        }

        [TestMethod]
        public void SaveFolders_EmptyList_LoadsDefaultInsteadOfEmptyEntry()
        {
            // Regression: saving no folders stored "", which split to one empty folder name.
            _store.SaveFolders(new string[0]);

            var folders = _store.LoadFolders();

            Assert.AreEqual(1, folders.Count);
            Assert.IsFalse(string.IsNullOrWhiteSpace(folders[0]));
        }

        [TestMethod]
        public void LoadFolders_IgnoresBlankEntries()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
            {
                key.SetValue("Folders", new[] { "", @"C:\Pics", " ", @"D:\More" }, RegistryValueKind.MultiString);
            }

            CollectionAssert.AreEqual(new[] { @"C:\Pics", @"D:\More" }, _store.LoadFolders().ToArray());
        }

        [TestMethod]
        public void LoadFolders_WrongValueType_TreatedAsMissing()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
            {
                key.SetValue("Folders", 42, RegistryValueKind.DWord);
            }

            Assert.AreEqual(1, _store.LoadFolders().Count);
        }

        [TestMethod]
        public void Folders_WithSemicolonInPath_RoundTrip()
        {
            _store.SaveFolders(new[] { @"C:\Odd;Name", @"D:\Pics" });

            CollectionAssert.AreEqual(new[] { @"C:\Odd;Name", @"D:\Pics" }, _store.LoadFolders().ToArray());
        }

        [TestMethod]
        public void MigrateFromLegacy_CopiesNewestVersionsSettings()
        {
            string legacy = _keyPath + @"\Legacy";
            WriteLegacy(legacy + @"\1.0.10.0", @"C:\Newest", new[] { @"C:\Newest\n.jpg" });
            WriteLegacy(legacy + @"\1.0.2.0", @"C:\Pics;;D:\More", new[] { @"C:\Pics\a.jpg" });

            _store.MigrateFromLegacy(legacy);

            CollectionAssert.AreEqual(new[] { @"C:\Newest" }, _store.LoadFolders().ToArray(),
                "1.0.10 is newer than 1.0.2 (compared as versions, not strings)");
            CollectionAssert.AreEqual(new[] { @"C:\Newest\n.jpg" }, _store.LoadRecentPictures().ToArray());
        }

        [TestMethod]
        public void MigrateFromLegacy_SplitsSemicolonListAndDropsBlanks()
        {
            string legacy = _keyPath + @"\Legacy";
            WriteLegacy(legacy + @"\1.0.2.0", @"C:\Pics;;D:\More;", new string[0]);

            _store.MigrateFromLegacy(legacy);

            CollectionAssert.AreEqual(new[] { @"C:\Pics", @"D:\More" }, _store.LoadFolders().ToArray());
        }

        [TestMethod]
        public void MigrateFromLegacy_DoesNotOverwriteExistingSettings()
        {
            string legacy = _keyPath + @"\Legacy";
            WriteLegacy(legacy + @"\1.0.2.0", @"C:\Old", new string[0]);
            _store.SaveFolders(new[] { @"E:\Current" });

            _store.MigrateFromLegacy(legacy);

            CollectionAssert.AreEqual(new[] { @"E:\Current" }, _store.LoadFolders().ToArray());
        }

        [TestMethod]
        public void MigrateFromLegacy_NoLegacyKey_DoesNothing()
        {
            _store.MigrateFromLegacy(_keyPath + @"\Missing");

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(_keyPath))
            {
                Assert.IsNull(key?.GetValue("Folders"));
            }
        }

        static void WriteLegacy(string path, string folderList, string[] recent)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(path))
            {
                key.SetValue("FolderList", folderList);
                key.SetValue("RecentPictures", recent, RegistryValueKind.MultiString);
            }
        }

        [TestMethod]
        public void RecentPictures_RoundTrip()
        {
            _store.SaveRecentPictures(new[] { @"C:\Pics\a.jpg", @"C:\Pics\b.jpg" });

            CollectionAssert.AreEqual(new[] { @"C:\Pics\a.jpg", @"C:\Pics\b.jpg" }, _store.LoadRecentPictures().ToArray());
        }

        [TestMethod]
        public void LoadRecentPictures_NothingSaved_IsEmpty()
        {
            Assert.AreEqual(0, _store.LoadRecentPictures().Count);
        }
    }
}
