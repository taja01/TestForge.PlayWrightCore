using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Playwright;
using TestForge.PlayWrightCore.Elements;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class BasePageTests
{
    [Test]
    public async Task IsLoadedAsync_UsesConfiguredLoadState()
    {
        var page = TestPage.CreateWithoutConfiguration();
        var browserPage = PageProxy.Create(out var state);
        page.SetPage(browserPage);

        Assert.That(await page.IsLoadedAsync(), Is.True);
        Assert.That(state.LoadState, Is.EqualTo(LoadState.DOMContentLoaded));
    }

    [Test]
    public async Task AssertComponentsVisibleAsync_ChecksComponentsConcurrently()
    {
        var page = TestPage.CreateWithoutConfiguration();
        var bothStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseChecks = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var startedCount = 0;
        void SignalStarted()
        {
            if (Interlocked.Increment(ref startedCount) == 2)
                bothStarted.TrySetResult();
        }

        var first = new BlockingVisibilityElement(SignalStarted, releaseChecks);
        var second = new BlockingVisibilityElement(SignalStarted, releaseChecks);

        var validation = page.AssertComponentsVisibleAsync(first, second);
        try
        {
            var checksStartedTogether = await Task.WhenAny(bothStarted.Task, Task.Delay(TimeSpan.FromSeconds(2))) == bothStarted.Task;
            Assert.That(checksStartedTogether, Is.True, "Both visibility checks should start before either completes.");
        }
        finally
        {
            releaseChecks.TrySetResult(true);
        }

        await validation;
        Assert.Multiple(() =>
        {
            Assert.That(first.CallCount, Is.EqualTo(1));
            Assert.That(second.CallCount, Is.EqualTo(1));
        });
    }

    private sealed class TestPage : BasePage
    {
        private TestPage() : base(null!) { }

        public static TestPage CreateWithoutConfiguration() =>
            (TestPage)RuntimeHelpers.GetUninitializedObject(typeof(TestPage));

        protected override LoadState PageLoadState => LoadState.DOMContentLoaded;

        public void SetPage(IPage page) =>
            typeof(BasePage).GetField("Page", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, page);

        public Task AssertComponentsVisibleAsync(params IVisibleElement[] components) =>
            base.AssertComponentsVisibleAsync(components);

        public override Task NavigateAsync() => Task.CompletedTask;
    }

    public class PageProxy : DispatchProxy
    {
        public LoadState? LoadState { get; private set; }

        public static IPage Create(out PageProxy state)
        {
            var page = Create<IPage, PageProxy>();
            state = (PageProxy)(object)page;
            return page;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(IPage.WaitForLoadStateAsync))
            {
                LoadState = (LoadState)args![0]!;
                return Task.CompletedTask;
            }

            throw new NotSupportedException($"Unexpected page member: {targetMethod?.Name}");
        }
    }

    private sealed class BlockingVisibilityElement(
        Action signalStarted,
        TaskCompletionSource<bool> releaseChecks) : IVisibleElement
    {
        public int CallCount { get; private set; }

        public Task<bool> IsVisibleAsync()
        {
            CallCount++;
            signalStarted();
            return releaseChecks.Task;
        }
    }
}
