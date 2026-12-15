using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;
using TestForge.PlayWrightCore.Config;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class PlaywrightSettingsTests
{
    [Test]
    public void PageLoadState_DefaultsToNetworkIdle()
    {
        var settings = new PlaywrightSettings();

        Assert.That(settings.PageLoadState, Is.EqualTo(LoadState.NetworkIdle));
    }

    [Test]
    public void PageLoadState_BindsFromConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PageLoadState"] = "DOMContentLoaded"
            })
            .Build();

        var settings = configuration.Get<PlaywrightSettings>();

        Assert.That(settings!.PageLoadState, Is.EqualTo(LoadState.DOMContentLoaded));
    }
}
