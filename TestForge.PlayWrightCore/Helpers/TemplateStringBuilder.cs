using System.Text.RegularExpressions;

namespace TestForge.PlayWrightCore.Helpers
{
    /// <summary>
    /// Fluent builder that replaces {placeholder} tokens in a template string
    /// sequentially, left-to-right, then cleans the result via <see cref="TextCleaner"/>.
    /// </summary>
    /// <example>
    /// const string template = "Hello, my name is {name} and I am {age}! I am really happy to see you in {city}.";
    /// string result = new TemplateStringBuilder(template)
    ///     .Replace("Tom")
    ///     .Replace("33")
    ///     .Replace("Budapest")
    ///     .Build();
    /// </example>
    public sealed class TemplateStringBuilder
    {
        private string _text;
        private int _varIndex;
        private readonly IReadOnlyList<string> _placeholders;

        public TemplateStringBuilder(string text)
        {
            _text = text;
            _varIndex = 0;
            _placeholders = Regex.Matches(text, @"\{.*?\}")
                                 .Select(m => m.Value)
                                 .ToList();
        }

        public TemplateStringBuilder(string text, bool clenBefore)
        {
            _text = text;
            _varIndex = 0;

            if (clenBefore)
            {
                _text = TextCleaner.Clean(_text);
            }

            _placeholders = Regex.Matches(_text, @"\{.*?\}")
                               .Select(m => m.Value)
                               .ToList();
        }

        /// <summary>
        /// Replaces the next sequential {placeholder} with <paramref name="value"/>.
        /// </summary>
        public TemplateStringBuilder Replace(string value)
        {
            if (_varIndex >= _placeholders.Count)
                throw new InvalidOperationException(
                    $"No more placeholders to replace. Template has {_placeholders.Count} placeholder(s).");

            _text = _text.Replace(_placeholders[_varIndex], value);
            _varIndex++;

            return this;
        }

        /// <summary>
        /// Returns the final cleaned string.
        /// </summary>
        public string Build() => TextCleaner.Clean(_text);
    }
}
