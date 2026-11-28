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
                key.SetValue("FolderList", @";C:\Pics;; ;D:\More;");
            }

            CollectionAssert.AreEqual(new[] { @"C:\Pics", @"D:\More" }, _store.LoadFolders().ToArray());
        }

        [TestMethod]
        public void LoadFolders_WrongValueType_TreatedAsMissing()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
            {
                key.SetValue("FolderList", 42, RegistryValueKind.DWord);
            }

            Assert.AreEqual(1, _store.LoadFolders().Count);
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
