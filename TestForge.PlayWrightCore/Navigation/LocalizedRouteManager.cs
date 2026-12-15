namespace TestForge.PlayWrightCore.Navigation
{
    public class LocalizedRouteManager
    {
        private readonly string _baseUrl;
        private readonly string _locale;
        private readonly IReadOnlyDictionary<string, Dictionary<string, string>> _routes;

        public LocalizedRouteManager(
            string baseUrl,
            IReadOnlyDictionary<string, Dictionary<string, string>> routes,
            string locale = "en-gb")
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _locale = locale.ToLowerInvariant();
            _routes = routes;
        }

        public string GetUrl(string routeKey)
        {
            if (!_routes.TryGetValue(routeKey, out var localizedRoutes))
                throw new ArgumentException($"Route '{routeKey}' not found", nameof(routeKey));

            if (!localizedRoutes.TryGetValue(_locale, out var path))
                throw new ArgumentException($"Route '{routeKey}' not found for locale '{_locale}'", nameof(routeKey));

            return string.IsNullOrEmpty(path)
                ? $"{_baseUrl}/{_locale}"
                : $"{_baseUrl}/{_locale}/{path}";
        }
    }
}
