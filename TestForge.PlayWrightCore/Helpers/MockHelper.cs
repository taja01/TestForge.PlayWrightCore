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
        public async Task MockApiResponseAsync(string urlPattern, int statusCode, object? responseBody = null)
        {
            await _page.RouteAsync(GetRoutePattern(urlPattern), async route =>
            {
                var response = new RouteFulfillOptions
                {
                    Status = statusCode,
                };

                if (responseBody != null)
                {
                    response.ContentType = "application/json; charset=utf-8";
                    response.Body = JsonSerializer.Serialize(responseBody);
                }

                await route.FulfillAsync(response);
                TestLogger.Info($"Mocked {urlPattern} with status {statusCode}");
            });
        }

        /// <summary>
        /// Mock API response from JSON file
        /// </summary>
        public async Task MockApiResponseFromFileAsync(string urlPattern, int statusCode, string jsonFilePath)
        {
            var jsonContent = await File.ReadAllTextAsync(jsonFilePath);

            await _page.RouteAsync(GetRoutePattern(urlPattern), async route =>
            {
                await route.FulfillAsync(new RouteFulfillOptions
                {
                    Status = statusCode,
                    ContentType = "application/json",
                    Body = jsonContent
                });
                TestLogger.Info($"Mocked {urlPattern} with status {statusCode} from file {jsonFilePath}");
            });
        }

        /// <summary>
        /// Mock API response with empty body
        /// </summary>
        public async Task MockApiEmptyResponseAsync(string urlPattern, int statusCode = 200)
        {
            await _page.RouteAsync(GetRoutePattern(urlPattern), async route =>
            {
                await route.FulfillAsync(new RouteFulfillOptions
                {
                    Status = statusCode,
                    ContentType = "application/json",
                    Body = "{}"
                });
                TestLogger.Info($"Mocked {urlPattern} with empty response, status {statusCode}");
            });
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
            await RegisterJsonResponseAsync(urlPattern, statusCode, body);
        }

        public async Task InterceptAndModifyRequestAsync(string urlPattern, Dictionary<string, string> headers)
        {
            await _page.RouteAsync(GetRoutePattern(urlPattern), async route =>
            {
                await route.ContinueAsync(new RouteContinueOptions { Headers = headers });
            });
        }

        private async Task RegisterJsonResponseAsync(string urlPattern, int statusCode, string body)
        {
            await _page.RouteAsync(GetRoutePattern(urlPattern), async route =>
            {
                await route.FulfillAsync(new RouteFulfillOptions
                {
                    Status = statusCode,
                    ContentType = "application/json",
                    Body = body
                });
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
