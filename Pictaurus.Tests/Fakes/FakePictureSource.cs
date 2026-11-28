using System.Collections.Generic;

namespace Pictaurus.Tests.Fakes
{
    /// <summary>Hands out a fixed sequence of "random" pictures, all in one folder.</summary>
    internal class FakePictureSource : IPictureSource
    {
        readonly Queue<Picture> _randomQueue = new Queue<Picture>();
        readonly HashSet<string> _existing = new HashSet<string>();

        public PictureFolder Folder { get; } = new PictureFolder(@"C:\Pics");

        public Picture Create(string name)
        {
            var picture = new Picture(@"C:\Pics\" + name);
            Folder.AddPicture(picture);
            _existing.Add(picture.Name);
            return picture;
        }

        public FakePictureSource WithRandom(params string[] names)
        {
            foreach (string name in names) _randomQueue.Enqueue(Create(name));
            return this;
        }

        public Picture GetRandomPicture() => _randomQueue.Count > 0 ? _randomQueue.Dequeue() : null;

        public Picture AddKnownFile(string path)
        {
            if (!_existing.Contains(path)) return null;
            var picture = new Picture(path);
            Folder.AddPicture(picture);
            return picture;
        }
    }
}
