namespace TestForge.PlayWrightCore.Navigation
{
    public class LocalizedRouteManager
    {
        private readonly string _baseUrl;
        private readonly string _locale;
        private static readonly Dictionary<string, Dictionary<string, string>> _routes = new()
        {
            ["DataSubjectRights"] = new()
            {
                ["en-gb"] = "information-and-services/about-us/data-subject-rights",
            },
            ["DeleteAccount"] = new()
            {
                ["en-gb"] = "information-and-services/compliments-and-complaints?action=delete-account",
            },
            ["ClaimComplaints"] = new()
            {
                ["en-gb"] = "information-and-services/compliments-and-complaints",
            },
            ["ThankYouPage"] = new()
            {
                ["en-gb"] = "information-and-services/compliments-and-complaints/your-request-has-been-sent#/76aeeff9",
            },
            ["TravelServiceRefund"] = new()
            {
                ["en-gb"] = "information-and-services/compliments-and-complaints?action=travel-service-refund",
            },
        };

        public LocalizedRouteManager(string baseUrl, string locale = "en-gb")
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _locale = locale.ToLowerInvariant();
        }

        public string GetUrl(string routeKey)
        {
            if (!_routes.ContainsKey(routeKey))
                throw new ArgumentException($"Route '{routeKey}' not found");

            if (!_routes[routeKey].ContainsKey(_locale))
                throw new ArgumentException($"Route '{routeKey}' not found for locale '{_locale}'");

            var path = _routes[routeKey][_locale];
            return string.IsNullOrEmpty(path)
                ? $"{_baseUrl}/{_locale}"
                : $"{_baseUrl}/{_locale}/{path}";
        }

        public static class RouteKeys
        {
            public const string DataSubjectRights = nameof(DataSubjectRights);
            public const string DeleteAccount = nameof(DeleteAccount);
            public const string ClaimComplaints = nameof(ClaimComplaints);
            public const string ThankYouPage = nameof(ThankYouPage);
            public const string TravelServiceRefund = nameof(TravelServiceRefund);
        }
    }
}
