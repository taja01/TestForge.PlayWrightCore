using System.Runtime.CompilerServices;
using TestForge.PlayWrightCore.Elements;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class BasePageTests
{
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

        public Task AssertComponentsVisibleAsync(params IVisibleElement[] components) =>
            base.AssertComponentsVisibleAsync(components);

        public override Task NavigateAsync() => Task.CompletedTask;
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
