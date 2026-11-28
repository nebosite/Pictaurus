using System;

namespace Pictaurus
{
    /// <summary>A picture file couldn't be read or decoded (missing, locked, corrupt, or an unsupported format).</summary>
    internal class ImageLoadException : Exception
    {
        public ImageLoadException(string path, Exception innerException)
            : base("Can't load " + path + ": " + innerException.Message, innerException)
        {
            Path = path;
        }

        public string Path { get; private set; }
    }
}
