using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Pictaurus.Tests.Fakes
{
    /// <summary>An in-memory directory tree. Directories can be marked unreadable or as junctions.</summary>
    internal class FakeFileSystem : IFileSystem
    {
        readonly HashSet<string> _files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> _directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> _unreadable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> _reparsePoints = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public FakeFileSystem AddFile(string path)
        {
            _files.Add(path);
            AddDirectory(Path.GetDirectoryName(path));
            return this;
        }

        public FakeFileSystem AddDirectory(string path)
        {
            while (!string.IsNullOrEmpty(path) && _directories.Add(path)) path = Path.GetDirectoryName(path);
            return this;
        }

        public FakeFileSystem MakeUnreadable(string directory)
        {
            _unreadable.Add(directory);
            return this;
        }

        public FakeFileSystem MakeReparsePoint(string directory)
        {
            AddDirectory(directory);
            _reparsePoints.Add(directory);
            return this;
        }

        public string[] GetFiles(string directory)
        {
            Check(directory);
            return _files.Where(f => string.Equals(Path.GetDirectoryName(f), directory, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        public string[] GetDirectories(string directory)
        {
            Check(directory);
            return _directories.Where(d => string.Equals(Path.GetDirectoryName(d), directory, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        public bool FileExists(string path) => _files.Contains(path);

        public bool IsReparsePoint(string directory) => _reparsePoints.Contains(directory);

        void Check(string directory)
        {
            if (_unreadable.Contains(directory)) throw new UnauthorizedAccessException("Access denied: " + directory);
            if (!_directories.Contains(directory)) throw new DirectoryNotFoundException(directory);
        }
    }
}
