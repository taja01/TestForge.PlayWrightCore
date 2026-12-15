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

        protected virtual LoadState PageLoadState =>
            PlayWrightConfigurationManager.Instance.PlaywrightSettings.PageLoadState;

        public virtual async Task<bool> IsLoadedAsync()
        {
            await Page.WaitForLoadStateAsync(PageLoadState);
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

        protected virtual TimeSpan ComponentsVisibilityTimeout => TimeSpan.FromSeconds(30);
        protected virtual TimeSpan ComponentsVisibilityPollingInterval => TimeSpan.FromSeconds(1);

        protected async Task AssertComponentsVisibleAsync(params IVisibleElement[] components)
        {
            string[] hiddenComponents = [];
            try
            {
                await RetryPolicy.Create()
                    .WithPollingInterval(ComponentsVisibilityPollingInterval)
                    .WithTimeout(ComponentsVisibilityTimeout)
                    .ExecuteAsync<bool?>(async () =>
                    {
                        var visibilityResults = await Task.WhenAll(components.Select(async component =>
                        {
                            var name = component is AbstractWebElementContainer element && !string.IsNullOrWhiteSpace(element.PropertyName)
                                ? element.PropertyName
                                : component.GetType().Name;
                            return (Name: name, IsVisible: await component.IsVisibleAsync());
                        }));
                        hiddenComponents = visibilityResults
                            .Where(result => !result.IsVisible)
                            .Select(result => result.Name)
                            .ToArray();
                        return hiddenComponents.Length == 0 ? true : null;
                    });
            }
            catch (TimeoutException) when (hiddenComponents.Length > 0)
            {
                throw new AssertionException(
                    $"The following element(s) are not visible:{Environment.NewLine}" +
                    string.Join(Environment.NewLine, hiddenComponents.Select(name => $"  - {name}")));
            }
        }

        public abstract Task NavigateAsync();

        public IPage GetPage() => Page;
    }
}
