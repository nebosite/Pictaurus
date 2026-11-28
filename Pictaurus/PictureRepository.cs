using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Threading;

namespace Pictaurus
{
    /// <summary>
    /// Every picture found under the configured folders. Folders are scanned on background
    /// threads; one unreadable directory is logged and skipped without stopping the rest.
    /// </summary>
    internal class PictureRepository : IPictureSource
    {
        static readonly HashSet<string> SupportedExtensions =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                // Formats GDI+ decodes on every Windows machine. HEIC/WebP are out of scope (decision D2).
                ".jpg", ".jpeg", ".jpe", ".png", ".bmp", ".gif", ".tif", ".tiff"
            };

        readonly IFileSystem _fileSystem;
        readonly Random _random;
        readonly object _lock = new object();
        readonly List<Picture> _allPictures = new List<Picture>();
        readonly Dictionary<string, Picture> _byPath = new Dictionary<string, Picture>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, PictureFolder> _folders = new Dictionary<string, PictureFolder>(StringComparer.OrdinalIgnoreCase);

        public PictureRepository(IFileSystem fileSystem, Random random = null)
        {
            _fileSystem = fileSystem;
            _random = random ?? new Random();
        }

        public int Count
        {
            get { lock (_lock) return _allPictures.Count; }
        }

        /// <summary>Scans each folder on a thread-pool thread and returns immediately.</summary>
        public void StartScan(IEnumerable<string> folders)
        {
            foreach (string folder in folders)
            {
                string root = folder;
                ThreadPool.QueueUserWorkItem(_ => Scan(root));
            }
        }

        /// <summary>Scans a folder tree synchronously.</summary>
        public void Scan(string directory)
        {
            try
            {
                foreach (string file in _fileSystem.GetFiles(directory))
                {
                    if (SupportedExtensions.Contains(Path.GetExtension(file))) Add(file);
                }

                foreach (string subdirectory in _fileSystem.GetDirectories(directory))
                {
                    if (!_fileSystem.IsReparsePoint(subdirectory)) Scan(subdirectory);
                }
            }
            catch (Exception e) when (IsFileSystemError(e))
            {
                Log.Error("Skipping folder that can't be read: " + directory, e);
            }
        }

        public Picture GetRandomPicture()
        {
            lock (_lock)
            {
                if (_allPictures.Count == 0) return null;
                return _allPictures[_random.Next(_allPictures.Count)];
            }
        }

        public Picture AddKnownFile(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !_fileSystem.FileExists(path)) return null;
                return Add(path);
            }
            catch (Exception e) when (IsFileSystemError(e))
            {
                Log.Error("Ignoring recent picture: " + path, e);
                return null;
            }
        }

        Picture Add(string file)
        {
            lock (_lock)
            {
                Picture existing;
                if (_byPath.TryGetValue(file, out existing)) return existing;

                string folderName = Path.GetDirectoryName(file);
                PictureFolder folder;
                if (!_folders.TryGetValue(folderName, out folder))
                {
                    folder = new PictureFolder(folderName);
                    _folders.Add(folderName, folder);
                }

                var picture = new Picture(file);
                folder.AddPicture(picture);
                _allPictures.Add(picture);
                _byPath.Add(file, picture);
                return picture;
            }
        }

        static bool IsFileSystemError(Exception e)
        {
            return e is IOException || e is UnauthorizedAccessException || e is SecurityException
                || e is ArgumentException || e is NotSupportedException;
        }
    }
}
