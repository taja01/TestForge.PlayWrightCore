using Microsoft.Playwright;
using TestForge.Retry;

namespace TestForge.PlayWrightCore.Elements
{
    public class SelectWebElement : AbstractWebElementContainer
    {
        public SelectWebElement(ILocator locator, string? propertyName) : base(locator, propertyName)
        {
        }

        public async Task SelectOptionByValueAsync(string value)
        {
            await RootElement.SelectOptionAsync(new SelectOptionValue { Value = value });
        }

        public async Task SelectOptionByLabelAsync(string label)
        {
            await RootElement.SelectOptionAsync(new SelectOptionValue { Label = label });
        }

        public async Task<List<string>> GetOptionValuesAsync()
        {
            var options = await RetryPolicy.Create()
                .WithPollingInterval(TimeSpan.FromSeconds(1))
                .WithTimeout(TimeSpan.FromSeconds(10))
                .ExecuteAsync(async () =>
                {
                    var o = await RootElement.Locator("option").AllAsync();

                    return o.Count > 0 ? o : null;

                }).ConfigureAwait(false);

            var values = new List<string>();
            foreach (var option in options)
            {
                values.Add(await option.GetAttributeAsync("value"));
            }
            return values;
        }

    }
}
