namespace Pictaurus
{
    /// <summary>The words and links for the help and release-notes windows.</summary>
    internal static class HelpContent
    {
        public const string RepositoryUrl = "https://github.com/nebosite/Pictaurus";
        public const string IssuesUrl = RepositoryUrl + "/issues";
        public const string ReleasesUrl = RepositoryUrl + "/releases";

        public const string HelpTitle = "Pictaurus help";

        public const string HelpText =
@"Pictaurus shows your photos as a slideshow across all of your screens.

KEYBOARD
    ←  →      Back and forward through the pictures you've seen
    ↑  ↓      Previous and next picture in the same folder
              (hold Shift to move 10 at a time)
    Space     Pause for 2 minutes (press again to resume)
    P         Pause for 30 minutes
    Tab       Thumbnails of recently seen pictures; click one to show it again
    C         Copy the picture to the clipboard
    I or ?    This help
    Esc       Close Pictaurus

MOUSE AND TOUCH
    Click or tap a picture to pause it. The Resume button counts down to when
    the slideshow carries on by itself.
    X closes Pictaurus. The X and ? buttons hide after 15 seconds; move the
    mouse, tap, or press a key to bring them back.
    Click the version in the lower-right corner to see what's new.

CHOOSING YOUR PHOTO FOLDERS
    Open Windows' screen saver settings, pick Pictaurus, and press Settings.";

        public const string HelpLinkText = "Ideas or bug reports? Please leave them at github.com/nebosite/Pictaurus/issues";

        public const string ReleaseNotesLinkText = "All releases and downloads: github.com/nebosite/Pictaurus/releases";
    }
}
