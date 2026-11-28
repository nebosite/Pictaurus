using System;
using System.Diagnostics;
using System.IO;

namespace Pictaurus
{
    /// <summary>
    /// Minimal thread-safe file log. A screensaver has nobody watching it, so errors
    /// go here instead of into message boxes or empty catch blocks.
    /// </summary>
    internal static class Log
    {
        const long MaxBytes = 1024 * 1024;
        static readonly object _lock = new object();

        /// <summary>Where the log is written. Tests point this at a temp file.</summary>
        public static string FilePath { get; set; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Pictaurus",
            "log.txt");

        public static void Info(string message)
        {
            Write("INFO ", message, null);
        }

        public static void Error(string message, Exception exception = null)
        {
            Write("ERROR", message, exception);
        }

        static void Write(string level, string message, Exception exception)
        {
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} {message}";
            if (exception != null) line += Environment.NewLine + "    " + exception;
            Debug.WriteLine(line);

            try
            {
                lock (_lock)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                    RollIfTooLarge();
                    File.AppendAllText(FilePath, line + Environment.NewLine);
                }
            }
            catch (IOException e)
            {
                Debug.WriteLine("Log write failed: " + e.Message);
            }
            catch (UnauthorizedAccessException e)
            {
                Debug.WriteLine("Log write failed: " + e.Message);
            }
        }

        static void RollIfTooLarge()
        {
            var info = new FileInfo(FilePath);
            if (!info.Exists || info.Length < MaxBytes) return;

            string oldPath = Path.ChangeExtension(FilePath, ".old.txt");
            File.Copy(FilePath, oldPath, true);
            File.Delete(FilePath);
        }
    }
}
