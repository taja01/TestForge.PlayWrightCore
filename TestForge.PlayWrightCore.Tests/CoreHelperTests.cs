using TestForge.PlayWrightCore.Helpers;
using TestForge.PlayWrightCore.Models;
using TestForge.PlayWrightCore.Navigation;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class CoreHelperTests
{
    [Test]
    public void TextCleaner_Clean_RemovesTagsAndNormalizesWhitespace()
    {
        var result = TextCleaner.Clean(" <p>Hello<br>World.</p>\nGoodbye! ");

        Assert.That(result, Is.EqualTo("Hello World. Goodbye!"));
    }

    [Test]
    public void TextCleaner_Normalize_CollapsesWhitespace()
    {
        var result = TextCleaner.Normalize("  one\t two\nthree  ");

        Assert.That(result, Is.EqualTo("one two three"));
    }

    [Test]
    public void TextCleaner_Clean_DecodesNonBreakingSpacesAndRemovesDirectionMarks()
    {
        var result = TextCleaner.Clean("one&nbsp;two\u200E");

        Assert.That(result, Is.EqualTo("one two"));
    }

    [Test]
    public void CurrencyFormatter_Format_UsesRequestedCultureAndCurrency()
    {
        var result = CurrencyFormatter.Format(1234.56m, "en-GB", "EUR");

        Assert.That(result, Is.EqualTo("€1,234.56"));
    }

    [Test]
    public void LocalizedRouteManager_GetUrl_CombinesBaseLocaleAndConfiguredRoute()
    {
        var configuredRoutes = new Dictionary<string, Dictionary<string, string>>
        {
            ["Home"] = new() { ["en-gb"] = "home" }
        };
        var routes = new LocalizedRouteManager("https://example.test/", configuredRoutes, "en-gb");

        var result = routes.GetUrl("Home");

        Assert.That(result, Is.EqualTo("https://example.test/en-gb/home"));
    }

    [Test]
    public void DataLayerEvent_InitializesAdditionalData()
    {
        var dataLayerEvent = new DataLayerEvent { Event = "page_view" };

        Assert.That(dataLayerEvent.AdditionalData, Is.Empty);
    }
}
