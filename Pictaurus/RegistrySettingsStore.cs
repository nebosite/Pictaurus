using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Win32;

namespace Pictaurus
{
    /// <summary>
    /// Settings under a fixed HKEY_CURRENT_USER key. Lists are stored as multi-string values,
    /// so paths can contain any character.
    /// </summary>
    internal class RegistrySettingsStore : ISettingsStore
    {
        public const string DefaultKeyPath = @"Software\Pictaurus";

        /// <summary>
        /// Where versions up to 1.0.2 stored settings (Application.UserAppDataRegistry). It
        /// contained the version number, so each upgrade silently lost the settings.
        /// </summary>
        public const string LegacyParentKeyPath = @"Software\Mightybits\Pictaurus";

        const string FoldersValue = "Folders";
        const string RecentPicturesValue = "RecentPictures";
        const string LegacyFoldersValue = "FolderList";

        readonly string _keyPath;

        public RegistrySettingsStore(string keyPath = DefaultKeyPath)
        {
            _keyPath = keyPath;
        }

        public IList<string> LoadFolders()
        {
            List<string> folders = CleanList(Read(FoldersValue) as string[]);
            if (folders.Count == 0) folders.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
            return folders;
        }

        public void SaveFolders(IEnumerable<string> folders)
        {
            Write(FoldersValue, CleanList(folders).ToArray());
        }

        public IList<string> LoadRecentPictures()
        {
            return CleanList(Read(RecentPicturesValue) as string[]);
        }

        public void SaveRecentPictures(IEnumerable<string> paths)
        {
            Write(RecentPicturesValue, CleanList(paths).ToArray());
        }

        /// <summary>
        /// One-time copy of the settings from the old versioned key (the newest version that has
        /// any). Does nothing once this store has folders of its own. The old key is left alone.
        /// </summary>
        public void MigrateFromLegacy(string legacyParentKeyPath = LegacyParentKeyPath)
        {
            if (Read(FoldersValue) != null) return;

            using (RegistryKey parent = Registry.CurrentUser.OpenSubKey(legacyParentKeyPath))
            {
                if (parent == null) return;

                string newestVersion = parent.GetSubKeyNames()
                    .Select(name => new { name, version = ParseVersion(name) })
                    .Where(v => v.version != null)
                    .OrderByDescending(v => v.version)
                    .Select(v => v.name)
                    .FirstOrDefault();
                if (newestVersion == null) return;

                using (RegistryKey legacy = parent.OpenSubKey(newestVersion))
                {
                    List<string> folders = CleanList((legacy.GetValue(LegacyFoldersValue) as string)?.Split(';'));
                    if (folders.Count == 0) return;

                    SaveFolders(folders);
                    SaveRecentPictures(CleanList(legacy.GetValue(RecentPicturesValue) as string[]));
                    Log.Info($"Migrated settings from HKCU\\{legacyParentKeyPath}\\{newestVersion}");
                }
            }
        }

        static Version ParseVersion(string text)
        {
            Version version;
            return Version.TryParse(text, out version) ? version : null;
        }

        static List<string> CleanList(IEnumerable<string> items)
        {
            return (items ?? Enumerable.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .ToList();
        }

        object Read(string name)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(_keyPath))
            {
                return key?.GetValue(name);
            }
        }

        void Write(string name, string[] value)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
            {
                key.SetValue(name, value, RegistryValueKind.MultiString);
            }
        }
    }
}
