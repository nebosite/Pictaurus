using System.Collections.Generic;

namespace Pictaurus
{
    /// <summary>Persisted user settings and state.</summary>
    internal interface ISettingsStore
    {
        /// <summary>The picture folders. Never empty: defaults to the user's Pictures folder.</summary>
        IList<string> LoadFolders();
        void SaveFolders(IEnumerable<string> folders);

        IList<string> LoadRecentPictures();
        void SaveRecentPictures(IEnumerable<string> paths);
    }
}
