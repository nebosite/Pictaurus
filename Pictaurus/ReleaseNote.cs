using System;
using System.Collections.Generic;

namespace Pictaurus
{
    /// <summary>One release in CHANGELOG.md.</summary>
    internal class ReleaseNote
    {
        public ReleaseNote(Version version, DateTime date, IList<string> items)
        {
            Version = version;
            Date = date;
            Items = items;
        }

        public Version Version { get; private set; }
        public DateTime Date { get; private set; }
        public IList<string> Items { get; private set; }

        /// <summary>What the version badge shows, for example "Pictaurus 2.0.0 · 2026-11-28".</summary>
        public string Label => $"Pictaurus {Version.ToString(3)} · {Date:yyyy-MM-dd}";
    }
}
