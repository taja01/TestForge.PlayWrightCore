using System.Reflection;
using Microsoft.Playwright;
using TestForge.PlayWrightCore.API;
using TestForge.PlayWrightCore.Helpers;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class MockHelperTests
{
    [Test]
    public async Task MockHelper_AddsConvenienceWildcardsToEndpointPattern()
    {
        var page = MockPageProxy.Create(out var state);
        var mockHelper = new MockHelper(page);

        await mockHelper.MockApiResponseAsync("api/items", 200, new { count = 2 });

        Assert.That(state.RoutePattern, Is.EqualTo("**/api/items*"));
    }

    [Test]
    public async Task MockResponseHandler_PreservesDirectPlaywrightGlobPattern()
    {
        var page = MockPageProxy.Create(out var state);
        var handler = new MockResponseHandler(page);
        const string pattern = "https://example.test/api/items/**";

        await handler.MockApiResponseAsync(pattern, new { count = 2 });

        Assert.That(state.RoutePattern, Is.EqualTo(pattern));
    }

    public class MockPageProxy : DispatchProxy
    {
        public string? RoutePattern { get; private set; }

        public static IPage Create(out MockPageProxy state)
        {
            var page = Create<IPage, MockPageProxy>();
            state = (MockPageProxy)(object)page;
            return page;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(IPage.RouteAsync))
            {
                RoutePattern = (string)args![0]!;
                return Task.FromResult<IAsyncDisposable>(new RouteRegistration());
            }

            throw new NotSupportedException($"Unexpected page member: {targetMethod?.Name}");
        }

        private sealed class RouteRegistration : IAsyncDisposable
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
