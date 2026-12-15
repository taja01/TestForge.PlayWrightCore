using Microsoft.Playwright;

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
            var options = RootElement.Locator("option");
            await options.First.WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Attached,
                Timeout = 10000
            }).ConfigureAwait(false);

            return (await options
                .EvaluateAllAsync<string[]>("options => options.map(option => option.value)"))
                .ToList();
        }

    }
}
