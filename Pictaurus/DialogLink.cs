namespace Pictaurus
{
    /// <summary>A clickable part of an InfoDialog's footer sentence: the words to underline and where they go.</summary>
    internal class DialogLink
    {
        public DialogLink(string text, string url)
        {
            Text = text;
            Url = url;
        }

        public string Text { get; private set; }
        public string Url { get; private set; }
    }
}
