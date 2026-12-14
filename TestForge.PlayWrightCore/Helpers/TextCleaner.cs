using System.Text.RegularExpressions;

namespace TestForge.PlayWrightCore.Helpers
{
    public static partial class TextCleaner
    {
        /// <summary>
        /// Cleans the given text by removing HTML tags, new lines, and non-breaking spaces.
        /// </summary>
        /// <param name="text">The string to clean.</param>
        /// <returns>The cleaned string.</returns>
        public static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            // Replace <br> and <br/> tags with a space
            text = BrTagRegex().Replace(text, " ");

            // Remove HTML tags
            text = HtmlTagRegex().Replace(text, string.Empty);

            // Replace new lines with space
            text = text.Replace("\n", " ");

            // Remove non-breaking spaces
            text = NonBreakingSpaceRegex().Replace(text, " ");

            // Remove left-to-right mark
            text = text.Replace("\u200E", string.Empty);

            // Ensure a space exists after sentence-ending punctuation when
            // immediately followed by an uppercase letter  →  "possible.We" → "possible. We"
            text = MissingSentenceSpaceRegex().Replace(text, "$1 $2");

            // Collapse multiple spaces into one
            text = MultipleSpacesRegex().Replace(text, " ");

            // Replace sequences of whitespace characters with a single space
            text = WhitespaceRegex().Replace(text, " ");

            // Trim leading and trailing whitespace
            return text.Trim();
        }

        /// <summary>
        /// Normalizes the text by trimming it and reducing all kinds of whitespace to single spaces.
        /// </summary>
        /// <param name="text">The string to normalize.</param>
        /// <returns>The normalized string.</returns>
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return WhitespaceRegex().Replace(text, " ").Trim();
        }

        #region Compiled Regex Patterns

        [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
        private static partial Regex BrTagRegex();

        [GeneratedRegex(@"<[^>]*>?")]
        private static partial Regex HtmlTagRegex();

        [GeneratedRegex(@"&nbsp;", RegexOptions.IgnoreCase)]
        private static partial Regex NonBreakingSpaceRegex();

        [GeneratedRegex(@"\s{2,}")]
        private static partial Regex MultipleSpacesRegex();

        [GeneratedRegex(@"\s+")]
        private static partial Regex WhitespaceRegex();

        [GeneratedRegex(@"([:.!?])([A-Z])")]
        private static partial Regex MissingSentenceSpaceRegex();
        #endregion
    }
}
