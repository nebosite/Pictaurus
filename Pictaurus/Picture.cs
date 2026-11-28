namespace Pictaurus
{
    internal class Picture
    {
        public Picture(string fileName)
        {
            Name = fileName;
        }

        /// <summary>Full path of the image file.</summary>
        public string Name { get; private set; }

        public PictureFolder Parent { get; set; }
    }
}
