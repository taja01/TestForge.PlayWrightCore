using Microsoft.Playwright;
using TestForge.PlayWrightCore.Config;
using TestForge.PlayWrightCore.Navigation;
using TestForge.Retry;

namespace TestForge.PlayWrightCore.Elements
{
    public abstract class BasePage
    {
        protected readonly IPage Page;
        protected readonly IBrowserContext Context;
        protected readonly LocalizedRouteManager RouteManager;

        protected BasePage(IPage page)
        {
            Page = page;
            Context = page.Context;

            var config = PlayWrightConfigurationManager.Instance;
            RouteManager = new LocalizedRouteManager(
                config.PlaywrightSettings.BaseUrl,
                config.RoutingSettings.Routes,
                config.RoutingSettings.DefaultLocale
            );
        }

        public virtual async Task<bool> IsLoadedAsync()
        {
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            return true;
        }

        public virtual async Task WaitToLoadAsync()
        {
            await RetryPolicy.Create()
                .WithTimeout(TimeSpan.FromSeconds(30))
                .WithPollingInterval(TimeSpan.FromSeconds(1))
                .Message($"Page failed to load within 30s.")
                .ExecuteAsync(async () =>
                {
                    return await IsLoadedAsync();
                });
        }

        protected async Task AssertComponentsVisibleAsync(params IVisibleElement[] components)
        {
            var results = await RetryPolicy.Create()
                .WithPollingInterval(TimeSpan.FromSeconds(1))
                .WithTimeout(TimeSpan.FromSeconds(30))
                .ExecuteAsync(async () =>
                {
                    var visibilityResults = new List<(string Name, bool IsVisible)>();
                    foreach (var component in components)
                    {
                        var isVisible = await component.IsVisibleAsync();
                        visibilityResults.Add((component.GetType().Name, isVisible));
                    }
                    return visibilityResults.Any(r => !r.IsVisible) ? null : visibilityResults;
                });

            var notVisible = results.Where(r => !r.IsVisible).Select(r => r.Name).ToList();

            if (notVisible.Count > 0)
                throw new AssertionException(
                    $"The following element(s) are not visible:{Environment.NewLine}" +
                    string.Join(Environment.NewLine, notVisible.Select(n => $"  - {n}")));
        }

        public abstract Task NavigateAsync();

        public IPage GetPage() => Page;
    }
}
