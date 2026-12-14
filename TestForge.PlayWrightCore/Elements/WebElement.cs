using Microsoft.Playwright;

namespace TestForge.PlayWrightCore.Elements
{
    public class WebElement(ILocator locator, string propertyName) : AbstractWebElementContainer(locator, propertyName)
    {
    }
}
