using System.Reflection;
using System.Text.Json;
using Microsoft.Playwright;
using TestForge.PlayWrightCore.Helpers;
using TestForge.PlayWrightCore.Models;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class GtmHelperTests
{
    [Test]
    public async Task GetEventsByNameAsync_FiltersDataLayerInTheBrowser()
    {
        using var dataLayer = JsonDocument.Parse("[{\"event\":\"page_view\",\"page\":\"home\"},{\"event\":\"click\",\"target\":\"button\"}]");
        using var filteredEvents = JsonDocument.Parse("[{\"event\":\"page_view\",\"page\":\"home\"}]");
        var page = PageProxy.Create(out var state);
        state.DataLayer = dataLayer.RootElement.Clone();
        state.FilteredEvents = filteredEvents.RootElement.Clone();
        var helper = new GtmHelper(page);

        var events = await helper.GetEventsByNameAsync("page_view");

        Assert.Multiple(() =>
        {
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0].Event, Is.EqualTo("page_view"));
            Assert.That(events[0].AdditionalData["page"].GetString(), Is.EqualTo("home"));
            Assert.That(state.FilterCallCount, Is.EqualTo(1));
            Assert.That(state.EventName, Is.EqualTo("page_view"));
            Assert.That(state.FilterExpression, Does.Contain("filter(item => item && item.event === eventName)"));
        });
    }

    [Test]
    public async Task ValidateEventTriggeredAsync_ReadsMatchingEventsOnlyAfterEventAppears()
    {
        using var dataLayer = JsonDocument.Parse("[{\"event\":\"page_view\",\"page\":\"home\"}]");
        var page = PageProxy.Create(out var state);
        state.DataLayer = dataLayer.RootElement.Clone();
        state.FilteredEvents = dataLayer.RootElement.Clone();
        var helper = new GtmHelper(page);

        await helper.ValidateEventTriggeredAsync(new GtmEventDetails
        {
            Event = "page_view",
            Page = "home"
        });

        Assert.Multiple(() =>
        {
            Assert.That(state.EventPresenceCheckCount, Is.Zero);
            Assert.That(state.FilterCallCount, Is.EqualTo(1));
            Assert.That(state.FullDataLayerReadCount, Is.Zero);
            Assert.That(state.EventName, Is.EqualTo("page_view"));
        });
    }

    public class PageProxy : DispatchProxy
    {
        public JsonElement DataLayer { get; set; }
        public JsonElement FilteredEvents { get; set; }
        public int EventPresenceCheckCount { get; private set; }
        public int FullDataLayerReadCount { get; private set; }
        public int FilterCallCount { get; private set; }
        public string? EventName { get; private set; }
        public string? FilterExpression { get; private set; }

        public static IPage Create(out PageProxy state)
        {
            var page = Create<IPage, PageProxy>();
            state = (PageProxy)(object)page;
            return page;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name != nameof(IPage.EvaluateAsync))
                throw new NotSupportedException($"Unexpected page member: {targetMethod?.Name}");

            var expression = (string)args![0]!;
            if (expression.Contains("events.length ? events : null", StringComparison.Ordinal))
            {
                FilterCallCount++;
                FilterExpression = expression;
                EventName = (string)args![1]!;
                return Task.FromResult<JsonElement?>(FilteredEvents);
            }

            if (expression.Contains("filter(item =>", StringComparison.Ordinal))
            {
                FilterCallCount++;
                FilterExpression = expression;
                EventName = (string)args![1]!;
                return Task.FromResult<JsonElement?>(FilteredEvents);
            }

            FullDataLayerReadCount++;
            return Task.FromResult<JsonElement?>(DataLayer);
        }
    }
}
