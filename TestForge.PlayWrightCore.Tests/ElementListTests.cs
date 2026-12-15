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
    public async Task ForEachAsync_StreamsLiveItemsInOrderWithoutMaterializingAllLocators()
    {
        var locator = MutableLocatorProxy.Create(out var state);
        state.Count = 3;
        var createdItems = 0;
        var visitedItems = new List<string>();
        var elementList = new ElementList<WebElement>(locator, item =>
        {
            createdItems++;
            return new WebElement(item, createdItems.ToString());
        });

        await elementList.ForEachAsync(item =>
        {
            visitedItems.Add(item.PropertyName);
            return Task.CompletedTask;
        });

        Assert.Multiple(() =>
        {
            Assert.That(visitedItems, Is.EqualTo(new[] { "1", "2", "3" }));
            Assert.That(createdItems, Is.EqualTo(3));
            Assert.That(state.AllCallCount, Is.Zero);
            Assert.That(state.CountCallCount, Is.EqualTo(1));
            Assert.That(state.NthCallCount, Is.EqualTo(3));
        });
    }

    [Test]
    public async Task FilterAsync_StreamsLiveItemsInOrderWithoutMaterializingAllLocators()
    {
        var locator = MutableLocatorProxy.Create(out var state);
        state.Count = 3;
        var createdItems = 0;
        var testedItems = new List<int>();
        var elementList = new ElementList<WebElement>(locator, item =>
        {
            createdItems++;
            return new WebElement(item, createdItems.ToString());
        });

        var filtered = await elementList.FilterAsync(item =>
        {
            testedItems.Add(int.Parse(item.PropertyName));
            return Task.FromResult(int.Parse(item.PropertyName) % 2 == 1);
        });

        Assert.Multiple(() =>
        {
            Assert.That(filtered.Select(item => item.PropertyName), Is.EqualTo(new[] { "1", "3" }));
            Assert.That(testedItems, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(createdItems, Is.EqualTo(3));
            Assert.That(state.AllCallCount, Is.Zero);
            Assert.That(state.CountCallCount, Is.EqualTo(1));
            Assert.That(state.NthCallCount, Is.EqualTo(3));
        });
    }

    [Test]
    public async Task FindAsync_CreatesOnlyItemsThroughFirstMatchWhenNotCached()
    {
        var locator = MutableLocatorProxy.Create(out var state);
        state.Count = 10;
        var createdItems = 0;
        var elementList = new ElementList<WebElement>(locator, item =>
        {
            createdItems++;
            return new WebElement(item, "item");
        });

        var result = await elementList.FindAsync(_ => Task.FromResult(true));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(createdItems, Is.EqualTo(1));
            Assert.That(state.AllCallCount, Is.Zero);
            Assert.That(state.CountCallCount, Is.EqualTo(1));
            Assert.That(state.NthCallCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task FindAsync_UsesCachedItemsWhenCachingIsEnabled()
    {
        var locator = MutableLocatorProxy.Create(out var state);
        var firstItem = MutableLocatorProxy.Create(out _);
        var secondItem = MutableLocatorProxy.Create(out _);
        state.Items = [firstItem, secondItem];
        var createdItems = 0;
        var elementList = new ElementList<WebElement>(locator, item =>
        {
            createdItems++;
            return new WebElement(item, "item");
        }, cacheItems: true);

        var result = await elementList.FindAsync(_ => Task.FromResult(true));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(createdItems, Is.EqualTo(2));
            Assert.That(state.AllCallCount, Is.EqualTo(1));
            Assert.That(state.NthCallCount, Is.Zero);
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
        public int CountCallCount { get; private set; }
        public IReadOnlyList<string> TextContents { get; set; } = [];
        public IReadOnlyList<ILocator> Items { get; set; } = [];
        public string? TextContent { get; set; }
        public int AllCallCount { get; private set; }
        public int NthCallCount { get; private set; }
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
            if (targetMethod?.Name == nameof(ILocator.CountAsync))
            {
                CountCallCount++;
                return Task.FromResult(Count);
            }

            if (targetMethod?.Name == nameof(ILocator.Nth))
            {
                NthCallCount++;
                return (ILocator)(object)this;
            }

            return targetMethod?.Name switch
            {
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
