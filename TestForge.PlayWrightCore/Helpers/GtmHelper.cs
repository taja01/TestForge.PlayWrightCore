using Microsoft.Playwright;
using System.Text.Json;
using TestForge.PlayWrightCore.Models;
using TestForge.Retry;

namespace TestForge.PlayWrightCore.Helpers
{
    public class GtmHelper(IPage page)
    {
        private readonly IPage _page = page;

        /// <summary>
        /// Clears GTM dataLayer
        /// </summary>
        public async Task ClearDataLayerAsync()
        {
            await _page.EvaluateAsync(@"
                if (window.dataLayer) {
                    window.dataLayer.length = 0;
                } else {
                    window.dataLayer = [];
                }
            ");
            TestLogger.Info("GTM dataLayer cleared");
        }

        /// <summary>
        /// Gets all GTM events by event name
        /// </summary>
        public async Task<List<DataLayerEvent>> GetEventsByNameAsync(string eventName)
        {
            var matchingEvents = await _page.EvaluateAsync(
                "eventName => Array.isArray(window.dataLayer) ? window.dataLayer.filter(item => item && item.event === eventName) : []",
                eventName);

            return ParseEvents(matchingEvents.Value);
        }

        /// <summary>
        /// Gets all events from GTM dataLayer
        /// </summary>
        public async Task<List<DataLayerEvent>> GetAllEventsAsync()
        {
            var jsonElement = await _page.EvaluateAsync("() => window.dataLayer || []");
            return ParseEvents(jsonElement.Value);
        }

        private static List<DataLayerEvent> ParseEvents(JsonElement jsonElement)
        {
            var events = new List<DataLayerEvent>();
            foreach (var element in jsonElement.EnumerateArray())
            {
                var dataLayerEvent = new DataLayerEvent();

                foreach (var property in element.EnumerateObject())
                {
                    if (property.Name == "event" && property.Value.ValueKind == JsonValueKind.String)
                    {
                        dataLayerEvent.Event = property.Value.GetString() ?? string.Empty;
                    }
                    else if (property.Value.ValueKind != JsonValueKind.Undefined &&
                             !(property.Value.ValueKind == JsonValueKind.String &&
                               property.Value.GetString()!.StartsWith("ref:", StringComparison.Ordinal)))
                    {
                        dataLayerEvent.AdditionalData[property.Name] = property.Value.Clone();
                    }
                }

                events.Add(dataLayerEvent);
            }

            return events;
        }

        /// <summary>
        /// Validates that a GTM event exists and contains expected attributes
        /// </summary>
        /// <param name="eventName">The name of the GTM event to validate</param>
        /// <param name="expectedAttributes">Dictionary of expected field-value pairs</param>
        /// <exception cref="AssertionException">Thrown when event is not found or attributes don't match</exception>
        public async Task ValidateEventAttributesAsync(string eventName, Dictionary<string, string> expectedAttributes)
        {
            var events = await GetEventsByNameAsync(eventName);

            if (events.Count == 0)
            {
                throw new AssertionException($"GTM event '{eventName}' was not found");
            }

            var latestEvent = events.Last();

            foreach (var attribute in expectedAttributes)
            {
                if (!latestEvent.AdditionalData.TryGetValue(attribute.Key, out var actualValue))
                {
                    throw new AssertionException($"GTM event attribute '{attribute.Key}' was not found in event '{eventName}'");
                }

                var actualValueString = actualValue.ToString();
                if (actualValueString != attribute.Value)
                {
                    throw new AssertionException($"Expected GTM event attribute '{attribute.Key}' to be '{attribute.Value}', but was '{actualValueString}'");
                }
            }

            TestLogger.Info($"GTM event '{eventName}' validated successfully with {expectedAttributes.Count} attributes");
        }

        public async Task ValidateEventTriggeredAsync(GtmEventDetails eventDetails)
        {
            var matchingEvents = await RetryPolicy.Create()
                .WithPollingInterval(TimeSpan.FromSeconds(1))
                .WithTimeout(TimeSpan.FromSeconds(10))
                .ExecuteAsync<JsonElement?>(async () =>
                {
                    return await _page.EvaluateAsync<JsonElement?>(
                        "eventName => { const events = Array.isArray(window.dataLayer) ? window.dataLayer.filter(item => item && item.event === eventName) : []; return events.length ? events : null; }",
                        eventDetails.Event);
                });

            var events = ParseEvents(matchingEvents.Value);
            Assert.That(events, Is.Not.Null.And.Not.Empty,
                $"Expected at least one '{eventDetails.Event}' GTM event");

            var eventData = events.Last().AdditionalData;
            var expectedAttributes = new Dictionary<string, string?>
            {
                ["page"] = eventDetails.Page,
                ["claim_section"] = eventDetails.Section,
                ["error"] = eventDetails.Error
            };

            Assert.Multiple(() =>
            {
                foreach (var (attributeName, expectedValue) in expectedAttributes)
                {
                    if (expectedValue == null)
                        continue;

                    var hasAttribute = eventData.TryGetValue(attributeName, out var actualValue);
                    Assert.That(hasAttribute, Is.True,
                        $"Expected GTM event '{eventDetails.Event}' to contain '{attributeName}'");
                    if (hasAttribute)
                    {
                        Assert.That(actualValue.ToString(), Is.EqualTo(expectedValue),
                            $"Expected '{attributeName}' to be '{expectedValue}'");
                    }
                }
            });
        }
    }
}
