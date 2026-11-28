namespace Pictaurus
{
    /// <summary>Where the slideshow gets its pictures from.</summary>
    internal interface IPictureSource
    {
        /// <summary>A random picture, or null if none are known yet.</summary>
        Picture GetRandomPicture();

        /// <summary>
        /// Registers a file we already know about (for example from the recent-pictures list)
        /// before the scan reaches it. Returns null if the file no longer exists.
        /// </summary>
        Picture AddKnownFile(string path);
    }
}
