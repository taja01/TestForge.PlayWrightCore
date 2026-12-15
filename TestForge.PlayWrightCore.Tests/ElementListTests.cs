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
    public async Task WaitForCountAsync_RefreshesCachedSnapshotBeforeChecking()
    {
        var locator = MutableLocatorProxy.Create(out var state);
        var elementList = new ElementList<WebElement>(
            locator,
            item => new WebElement(item, "item"),
            cacheItems: true);

        await elementList.ItemsAsync();
        state.Count = 1;

        await elementList.WaitForCountAsync(expectedCount: 1, timeout: 0);

        Assert.That(await elementList.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task WaitForCountAsync_ObservesPreCanceledToken()
    {
        var locator = MutableLocatorProxy.Create(out _);
        var elementList = new ElementList<WebElement>(locator, item => new WebElement(item, "item"));
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        Assert.That(
            await Assert.ThrowsAsync<OperationCanceledException>(async () =>
                await elementList.WaitForCountAsync(1, cancellationToken: cancellationTokenSource.Token)),
            Is.Not.Null);
    }

    [Test]
    public async Task WaitForCountAsync_ThrowsWhenCountDoesNotMatchAtZeroTimeout()
    {
        var locator = MutableLocatorProxy.Create(out _);
        var elementList = new ElementList<WebElement>(locator, item => new WebElement(item, "item"));

        var exception = await Assert.ThrowsAsync<TimeoutException>(async () =>
            await elementList.WaitForCountAsync(expectedCount: 1, timeout: 0));

        Assert.That(exception!.Message, Does.Contain("within 0ms"));
    }

    [Test]
    public async Task WaitForCountAsync_RejectsNegativeArguments()
    {
        var locator = MutableLocatorProxy.Create(out _);
        var elementList = new ElementList<WebElement>(locator, item => new WebElement(item, "item"));

        var negativeCountException = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            async () => await elementList.WaitForCountAsync(-1));
        var negativeTimeoutException = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            async () => await elementList.WaitForCountAsync(0, -1));

        Assert.Multiple(() =>
        {
            Assert.That(negativeCountException!.ParamName, Is.EqualTo("expectedCount"));
            Assert.That(negativeTimeoutException!.ParamName, Is.EqualTo("timeout"));
        });
    }

    [Test]
    public async Task GetAllTextContentsAsync_UsesBatchedLocatorReadByDefault()
    {
        var locator = MutableLocatorProxy.Create(out var state);
        state.TextContents = ["first", "second"];
        var elementList = new ElementList<WebElement>(locator, item => new WebElement(item, "item"));

        var texts = await elementList.GetAllTextContentsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(texts, Is.EqualTo(new[] { "first", "second" }));
            Assert.That(state.AllTextContentsCallCount, Is.EqualTo(1));
            Assert.That(state.AllCallCount, Is.Zero);
        });
    }

    [Test]
    public async Task GetAllTextContentsAsync_UsesCachedItemsWhenCachingIsEnabled()
    {
        var locator = MutableLocatorProxy.Create(out var state);
        var firstItem = MutableLocatorProxy.Create(out var firstItemState);
        firstItemState.TextContent = "first";
        var secondItem = MutableLocatorProxy.Create(out var secondItemState);
        secondItemState.TextContent = "second";
        state.Items = [firstItem, secondItem];
        var elementList = new ElementList<WebElement>(
            locator,
            item => new WebElement(item, "item"),
            cacheItems: true);

        var texts = await elementList.GetAllTextContentsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(texts, Is.EqualTo(new[] { "first", "second" }));
            Assert.That(state.AllTextContentsCallCount, Is.Zero);
            Assert.That(firstItemState.TextContentCallCount, Is.EqualTo(1));
            Assert.That(secondItemState.TextContentCallCount, Is.EqualTo(1));
        });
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
        public IReadOnlyList<string> TextContents { get; set; } = [];
        public IReadOnlyList<ILocator> Items { get; set; } = [];
        public string? TextContent { get; set; }
        public int AllCallCount { get; private set; }
        public int AllTextContentsCallCount { get; private set; }
        public int TextContentCallCount { get; private set; }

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
                nameof(ILocator.AllAsync) => GetAllAsync(),
                nameof(ILocator.AllTextContentsAsync) => GetAllTextContentsAsync(),
                nameof(ILocator.TextContentAsync) => GetTextContentAsync(),
                _ => throw new NotSupportedException($"Unexpected locator member: {targetMethod?.Name}")
            };
        }

        private Task<IReadOnlyList<ILocator>> GetAllAsync()
        {
            AllCallCount++;
            return Task.FromResult(Items);
        }

        private Task<IReadOnlyList<string>> GetAllTextContentsAsync()
        {
            AllTextContentsCallCount++;
            return Task.FromResult(TextContents);
        }

        private Task<string?> GetTextContentAsync()
        {
            TextContentCallCount++;
            return Task.FromResult(TextContent);
        }
    }
}
