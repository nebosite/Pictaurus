using System;
using System.Drawing;

namespace Pictaurus
{
    /// <summary>Facts about a picture file, shown under its name while the slideshow is paused.</summary>
    internal class PictureDetails
    {
        public PictureDetails(DateTime date, bool dateIsFromCamera, GpsPosition location, long fileSize,
            Size resolution, string description, bool canEditDescription)
        {
            Date = date;
            DateIsFromCamera = dateIsFromCamera;
            Location = location;
            FileSize = fileSize;
            Resolution = resolution;
            Description = description;
            CanEditDescription = canEditDescription;
        }

        /// <summary>When the picture was taken, or the file's date if the camera didn't record one.</summary>
        public DateTime Date { get; private set; }
        public bool DateIsFromCamera { get; private set; }

        /// <summary>Null if the picture has no GPS position.</summary>
        public GpsPosition Location { get; private set; }

        public long FileSize { get; private set; }

        /// <summary>Full size in pixels, as shown (after EXIF rotation).</summary>
        public Size Resolution { get; private set; }

        /// <summary>The caption stored in the file. Changes when the user edits it.</summary>
        public string Description { get; set; }

        /// <summary>False for formats that can't store a description (PNG, BMP, GIF).</summary>
        public bool CanEditDescription { get; private set; }
    }
}
