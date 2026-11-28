namespace Pictaurus
{
    /// <summary>The file-system calls the picture scan needs, so it can be tested with a fake.</summary>
    internal interface IFileSystem
    {
        string[] GetFiles(string directory);
        string[] GetDirectories(string directory);
        bool FileExists(string path);

        /// <summary>True for junctions and symbolic links, which the scan skips to avoid loops.</summary>
        bool IsReparsePoint(string directory);
    }
}
