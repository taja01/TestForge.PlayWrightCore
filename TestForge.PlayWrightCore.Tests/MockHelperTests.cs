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
    public async Task MockHelper_FulfillsObjectResponseWithStatusAndJson()
    {
        var page = MockPageProxy.Create(out var pageState);
        var route = MockRouteProxy.Create(out var routeState);
        var mockHelper = new MockHelper(page);

        await mockHelper.MockApiResponseAsync("api/items", 201, new { count = 2 });
        await pageState.RouteHandler!(route);

        Assert.Multiple(() =>
        {
            Assert.That(routeState.Response!.Status, Is.EqualTo(201));
            Assert.That(routeState.Response.ContentType, Is.EqualTo("application/json; charset=utf-8"));
            Assert.That(routeState.Response.Body, Is.EqualTo("{\"count\":2}"));
        });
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
        public Func<IRoute, Task>? RouteHandler { get; private set; }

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
                RouteHandler = (Func<IRoute, Task>)args[1]!;
                return Task.FromResult<IAsyncDisposable>(new RouteRegistration());
            }

            throw new NotSupportedException($"Unexpected page member: {targetMethod?.Name}");
        }

        private sealed class RouteRegistration : IAsyncDisposable
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    public class MockRouteProxy : DispatchProxy
    {
        public RouteFulfillOptions? Response { get; private set; }

        public static IRoute Create(out MockRouteProxy state)
        {
            var route = Create<IRoute, MockRouteProxy>();
            state = (MockRouteProxy)(object)route;
            return route;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(IRoute.FulfillAsync))
            {
                Response = (RouteFulfillOptions)args![0]!;
                return Task.CompletedTask;
            }

            throw new NotSupportedException($"Unexpected route member: {targetMethod?.Name}");
        }
    }
}
