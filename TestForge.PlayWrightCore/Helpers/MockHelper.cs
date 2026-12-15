using System.Text.Json;
using Microsoft.Playwright;

namespace TestForge.PlayWrightCore.Helpers
{
    public class MockHelper
    {
        private readonly IPage _page;
        private readonly bool _wrapUrlPatterns;

        public MockHelper(IPage page) : this(page, wrapUrlPatterns: true)
        {
        }

        internal MockHelper(IPage page, bool wrapUrlPatterns)
        {
            _page = page;
            _wrapUrlPatterns = wrapUrlPatterns;
        }

        private string GetRoutePattern(string urlPattern) =>
            _wrapUrlPatterns ? $"**/{urlPattern}*" : urlPattern;

        /// <summary>
        /// Mock API response with specific status code and body
        /// </summary>
        public Task MockApiResponseAsync(string urlPattern, int statusCode, object? responseBody = null)
        {
            var body = responseBody == null ? null : JsonSerializer.Serialize(responseBody);
            var contentType = responseBody == null ? null : "application/json; charset=utf-8";
            return RegisterResponseAsync(urlPattern, statusCode, body, contentType);
        }

        /// <summary>
        /// Mock API response from JSON file
        /// </summary>
        public async Task MockApiResponseFromFileAsync(string urlPattern, int statusCode, string jsonFilePath)
        {
            var jsonContent = await File.ReadAllTextAsync(jsonFilePath);
            await RegisterResponseAsync(urlPattern, statusCode, jsonContent, "application/json");
            TestLogger.Info($"Mocked {urlPattern} with status {statusCode} from file {jsonFilePath}");
        }

        /// <summary>
        /// Mock API response with empty body
        /// </summary>
        public async Task MockApiEmptyResponseAsync(string urlPattern, int statusCode = 200)
        {
            await RegisterResponseAsync(urlPattern, statusCode, "{}", "application/json");
            TestLogger.Info($"Mocked {urlPattern} with empty response, status {statusCode}");
        }

        /// <summary>
        /// Clear all route mocks
        /// </summary>
        public async Task ClearAllMocksAsync()
        {
            await _page.UnrouteAllAsync();
            TestLogger.Info("All API mocks cleared");
        }

        public async Task MockApiFailureAsync(string urlPattern, int statusCode = 500, string errorMessage = "Internal Server Error")
        {
            var body = JsonSerializer.Serialize(new { error = errorMessage });
            await RegisterResponseAsync(urlPattern, statusCode, body, "application/json");
        }

        public async Task InterceptAndModifyRequestAsync(string urlPattern, Dictionary<string, string> headers)
        {
            await _page.RouteAsync(GetRoutePattern(urlPattern), async route =>
            {
                await route.ContinueAsync(new RouteContinueOptions { Headers = headers });
            });
        }

        private async Task RegisterResponseAsync(string urlPattern, int statusCode, string? body, string? contentType)
        {
            await _page.RouteAsync(GetRoutePattern(urlPattern), async route =>
            {
                var response = new RouteFulfillOptions { Status = statusCode };
                if (contentType != null)
                    response.ContentType = contentType;
                if (body != null)
                    response.Body = body;

                await route.FulfillAsync(response);
            });
        }

        /// <summary>
        /// Remove specific mock
        /// </summary>
        public async Task RemoveMockAsync(string urlPattern)
        {
            await _page.UnrouteAsync(GetRoutePattern(urlPattern));
            TestLogger.Info($"Mock removed for {urlPattern}");
        }
    }
}
