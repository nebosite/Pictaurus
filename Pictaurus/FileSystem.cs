using System.IO;

namespace Pictaurus
{
    internal class FileSystem : IFileSystem
    {
        public string[] GetFiles(string directory) => Directory.GetFiles(directory);

        public string[] GetDirectories(string directory) => Directory.GetDirectories(directory);

        public bool FileExists(string path) => File.Exists(path);

        public bool IsReparsePoint(string directory) =>
            (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0;
    }
}
