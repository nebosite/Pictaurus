using System;

namespace Pictaurus
{
    internal static class CountdownText
    {
        /// <summary>
        /// "mm:ss", rounded up to the whole second, so it reads 00:01 (not 00:00) until the
        /// moment the slideshow actually resumes.
        /// </summary>
        public static string Format(TimeSpan remaining)
        {
            int seconds = (int)Math.Ceiling(Math.Max(0, remaining.TotalSeconds) - 1e-9);
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }
}
