using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace TestForge.PlayWrightCore.Elements
{
    public class InputWebElement(ILocator locator, string propertyName) : AbstractWebElementContainer(locator, propertyName)
    {
        public async Task FillAsync(string text) => await RootElement.FillAsync(text);
        public async Task ClearAsync() => await RootElement.ClearAsync();
        public async Task TypeAsync(string text, int? delay = null) => await RootElement.PressSequentiallyAsync(text, new LocatorPressSequentiallyOptions { Delay = delay });
        public async Task SetInputFilesAsync(string filePath) => await RootElement.SetInputFilesAsync(filePath);
        public async Task SetInputFilesAsync(params string[] filePaths) => await RootElement.SetInputFilesAsync(filePaths);
        public async Task SetInputFilesAsync(FilePayload filePayload) => await RootElement.SetInputFilesAsync(filePayload);
        // Input Value Assertions
        public async Task ValidateInputEmptyAsync()
        {
            await Expect(RootElement).ToBeEmptyAsync();
        }

        public virtual async Task ValidateInputNotEmptyAsync()
        {
            await Expect(RootElement).Not.ToBeEmptyAsync();
        }

        public async Task ValidateInputValueAsync(string expectedValue)
        {
            await Expect(RootElement).ToHaveValueAsync(expectedValue);
        }

        public async Task ValidateInputValueAsync(Regex expectedPattern)
        {
            await Expect(RootElement).ToHaveValueAsync(expectedPattern);
        }

        public async Task<string> GetInputValueAsync() => await RootElement.InputValueAsync();
    }
}
