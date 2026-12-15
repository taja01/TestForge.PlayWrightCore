using TestForge.PlayWrightCore.Config;
using TestForge.PlayWrightCore.Navigation;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class RoutingSettingsTests
{
    [Test]
    public void Routes_CanDefineDifferentPathsForEachLocale()
    {
        var settings = new RoutingSettings
        {
            Routes = new Dictionary<string, Dictionary<string, string>>
            {
                ["Home"] = new()
                {
                    ["en-gb"] = "welcome",
                    ["fr-fr"] = "bienvenue"
                }
            }
        };

        var routes = new LocalizedRouteManager("https://example.test", settings.Routes, "FR-FR");

        Assert.That(routes.GetUrl("Home"), Is.EqualTo("https://example.test/fr-fr/bienvenue"));
    }
}
