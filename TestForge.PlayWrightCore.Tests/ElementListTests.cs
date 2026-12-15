using System.Reflection;
using Microsoft.Playwright;
using TestForge.PlayWrightCore.Elements;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class ElementListTests
{
    [Test]
    public async Task CountAsync_ReflectsCurrentLocatorCountByDefault()
    {
        var locator = MutableLocatorProxy.Create(out var state);
        var elementList = new ElementList<WebElement>(locator, item => new WebElement(item, "item"));

        await elementList.ItemsAsync();
        state.Count = 2;
        Assert.That(await elementList.CountAsync(), Is.EqualTo(2));

        state.Count = 4;
        Assert.That(await elementList.CountAsync(), Is.EqualTo(4));
    }

    [Test]
    public async Task CountAsync_UsesCachedSnapshotOnlyWhenOptedIn()
    {
        var locator = MutableLocatorProxy.Create(out var state);
        var elementList = new ElementList<WebElement>(
            locator,
            item => new WebElement(item, "item"),
            cacheItems: true);

        await elementList.ItemsAsync();
        state.Count = 2;

        Assert.That(await elementList.CountAsync(), Is.Zero);

        elementList.Refresh();

        Assert.That(await elementList.CountAsync(), Is.EqualTo(2));
    }

    public class MutableLocatorProxy : DispatchProxy
    {
        public int Count { get; set; }

        public static ILocator Create(out MutableLocatorProxy state)
        {
            var locator = Create<ILocator, MutableLocatorProxy>();
            state = (MutableLocatorProxy)(object)locator;
            return locator;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            return targetMethod?.Name switch
            {
                nameof(ILocator.CountAsync) => Task.FromResult(Count),
                nameof(ILocator.AllAsync) => Task.FromResult<IReadOnlyList<ILocator>>([]),
                _ => throw new NotSupportedException($"Unexpected locator member: {targetMethod?.Name}")
            };
        }
    }
}
