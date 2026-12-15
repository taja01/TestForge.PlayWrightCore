using Microsoft.Playwright;
using TestForge.PlayWrightCore.Helpers;

namespace TestForge.PlayWrightCore.API
{
    public class MockResponseHandler
    {
        private readonly MockHelper _mockHelper;

        public MockResponseHandler(IPage page)
        {
            _mockHelper = new MockHelper(page, wrapUrlPatterns: false);
        }

        public Task MockApiResponseAsync<T>(string urlPattern, T responseData, int statusCode = 200) =>
            _mockHelper.MockApiResponseAsync(urlPattern, statusCode, responseData);

        public Task MockApiResponseFromFileAsync(string urlPattern, string jsonFilePath, int statusCode = 200) =>
            _mockHelper.MockApiResponseFromFileAsync(urlPattern, statusCode, jsonFilePath);

        public Task MockApiFailureAsync(string urlPattern, int statusCode = 500, string errorMessage = "Internal Server Error") =>
            _mockHelper.MockApiFailureAsync(urlPattern, statusCode, errorMessage);

        public Task InterceptAndModifyRequestAsync(string urlPattern, Dictionary<string, string> headers) =>
            _mockHelper.InterceptAndModifyRequestAsync(urlPattern, headers);

        public Task UnrouteAllAsync() => _mockHelper.ClearAllMocksAsync();
    }
}
