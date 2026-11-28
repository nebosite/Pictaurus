using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Pictaurus
{
    /// <summary>
    /// Reads CHANGELOG.md (embedded in the app). Each release is a "## 1.2.3 - yyyy-MM-dd"
    /// heading followed by "- item" lines.
    /// </summary>
    internal static class ReleaseNotes
    {
        const string ResourceName = "Pictaurus.CHANGELOG.md";
        static readonly Regex Heading = new Regex(@"^##\s+(\d+\.\d+\.\d+)\s+[-–—]\s+(\d{4}-\d{2}-\d{2})\s*$");
        static readonly Lazy<IList<ReleaseNote>> Embedded = new Lazy<IList<ReleaseNote>>(ReadEmbedded);

        /// <summary>The release this build is (the newest entry).</summary>
        public static ReleaseNote Current => Embedded.Value.First();

        public static IList<ReleaseNote> LoadEmbedded() => Embedded.Value;

        public static IList<ReleaseNote> Parse(string markdown)
        {
            var notes = new List<ReleaseNote>();
            List<string> items = null;

            foreach (string rawLine in (markdown ?? "").Replace("\r\n", "\n").Split('\n'))
            {
                string line = rawLine.TrimEnd();
                Match heading = Heading.Match(line);
                if (heading.Success)
                {
                    items = new List<string>();
                    notes.Add(new ReleaseNote(
                        Version.Parse(heading.Groups[1].Value),
                        DateTime.ParseExact(heading.Groups[2].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                        items));
                }
                else if (line.StartsWith("#"))
                {
                    items = null; // some other heading: its bullets aren't release notes
                }
                else if (items != null && line.StartsWith("- "))
                {
                    items.Add(line.Substring(2).Trim());
                }
                else if (items != null && items.Count > 0 && line.StartsWith(" ") && line.Trim().Length > 0)
                {
                    items[items.Count - 1] += " " + line.Trim(); // continuation of a wrapped item
                }
            }
            return notes;
        }

        /// <summary>Plain text for the "what's new" window.</summary>
        public static string FormatForDisplay(IEnumerable<ReleaseNote> notes)
        {
            var text = new StringBuilder();
            foreach (ReleaseNote note in notes)
            {
                if (text.Length > 0) text.AppendLine();
                text.AppendLine($"{note.Version.ToString(3)}  ({note.Date:yyyy-MM-dd})");
                foreach (string item in note.Items) text.AppendLine("  • " + item);
            }
            return text.ToString();
        }

        static IList<ReleaseNote> ReadEmbedded()
        {
            using (Stream stream = typeof(ReleaseNotes).Assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null) throw new InvalidOperationException(ResourceName + " is not embedded in the assembly");
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return Parse(reader.ReadToEnd());
                }
            }
        }
    }
}
