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
    public async Task ValidateEventTriggeredAsync_ReadsFullDataLayerOnlyAfterEventAppears()
    {
        using var dataLayer = JsonDocument.Parse("[{\"event\":\"page_view\",\"page\":\"home\"}]");
        var page = PageProxy.Create(out var state);
        state.DataLayer = dataLayer.RootElement.Clone();
        var helper = new GtmHelper(page);

        await helper.ValidateEventTriggeredAsync(new GtmEventDetails
        {
            Event = "page_view",
            Page = "home"
        });

        Assert.Multiple(() =>
        {
            Assert.That(state.EventPresenceCheckCount, Is.EqualTo(1));
            Assert.That(state.FullDataLayerReadCount, Is.EqualTo(1));
            Assert.That(state.EventName, Is.EqualTo("page_view"));
        });
    }

    public class PageProxy : DispatchProxy
    {
        public JsonElement DataLayer { get; set; }
        public int EventPresenceCheckCount { get; private set; }
        public int FullDataLayerReadCount { get; private set; }
        public string? EventName { get; private set; }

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

            if (targetMethod.IsGenericMethod)
            {
                EventPresenceCheckCount++;
                EventName = (string)args![1]!;
                return Task.FromResult(true);
            }

            FullDataLayerReadCount++;
            return Task.FromResult<JsonElement?>(DataLayer);
        }
    }
}
