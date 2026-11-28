using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Pictaurus
{
    /// <summary>Settings stored under a key in HKEY_CURRENT_USER.</summary>
    internal class RegistrySettingsStore : ISettingsStore
    {
        const string FoldersValue = "FolderList";
        const string RecentPicturesValue = "RecentPictures";

        readonly string _keyPath;

        /// <summary>The key Application.UserAppDataRegistry uses (it includes the version number).</summary>
        public static string LegacyKeyPath =>
            $@"Software\{Application.CompanyName}\{Application.ProductName}\{Application.ProductVersion}";

        public RegistrySettingsStore(string keyPath)
        {
            _keyPath = keyPath;
        }

        public IList<string> LoadFolders()
        {
            string joined = Read(FoldersValue) as string;
            List<string> folders = CleanList(joined?.Split(';'));
            if (folders.Count == 0) folders.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
            return folders;
        }

        public void SaveFolders(IEnumerable<string> folders)
        {
            Write(FoldersValue, string.Join(";", CleanList(folders)), RegistryValueKind.String);
        }

        public IList<string> LoadRecentPictures()
        {
            return CleanList(Read(RecentPicturesValue) as string[]);
        }

        public void SaveRecentPictures(IEnumerable<string> paths)
        {
            Write(RecentPicturesValue, CleanList(paths).ToArray(), RegistryValueKind.MultiString);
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

        void Write(string name, object value, RegistryValueKind kind)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
            {
                key.SetValue(name, value, kind);
            }
        }
    }
}
