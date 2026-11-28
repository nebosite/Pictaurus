namespace Pictaurus
{
    internal enum ScreenSaverMode
    {
        ScreenSaver,
        Preview,
        Configure,
        Debug,

        /// <summary>The arguments can't be acted on (for example /p without a window handle).</summary>
        Invalid
    }
}
