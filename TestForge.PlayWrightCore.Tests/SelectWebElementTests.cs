using System.Reflection;
using Microsoft.Playwright;
using TestForge.PlayWrightCore.Elements;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class SelectWebElementTests
{
    [Test]
    public async Task GetOptionValuesAsync_ReturnsTheDomValueProperty()
    {
        var root = LocatorProxy.Create(out var rootState);
        rootState.OptionValues = ["explicit-value", "Visible label"];
        var select = new SelectWebElement(root, "country");

        var values = await select.GetOptionValuesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(rootState.LocatorSelector, Is.EqualTo("option"));
            Assert.That(rootState.ChildState!.WaitForCallCount, Is.EqualTo(1));
            Assert.That(rootState.ChildState.WaitForOptions!.State, Is.EqualTo(WaitForSelectorState.Attached));
            Assert.That(rootState.ChildState.WaitForOptions.Timeout, Is.EqualTo(10000));
            Assert.That(rootState.ChildState.EvaluatedExpression, Is.EqualTo("options => options.map(option => option.value)"));
            Assert.That(rootState.ChildState.EvaluateAllCallCount, Is.EqualTo(1));
            Assert.That(values, Is.EqualTo(new[] { "explicit-value", "Visible label" }));
        });
    }

    public class LocatorProxy : DispatchProxy
    {
        public string? LocatorSelector { get; private set; }
        public string? EvaluatedExpression { get; private set; }
        public LocatorProxy? ChildState { get; private set; }
        public int WaitForCallCount { get; private set; }
        public LocatorWaitForOptions? WaitForOptions { get; private set; }
        public int EvaluateAllCallCount { get; private set; }
        public string[] OptionValues { get; set; } = [];

        public static ILocator Create(out LocatorProxy state)
        {
            var locator = Create<ILocator, LocatorProxy>();
            state = (LocatorProxy)(object)locator;
            return locator;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(ILocator.Locator))
            {
                LocatorSelector = (string)args![0]!;
                var locator = Create(out var locatorState);
                ChildState = locatorState;
                locatorState.OptionValues = OptionValues;
                return locator;
            }

            if (targetMethod?.Name == $"get_{nameof(ILocator.First)}")
                return (ILocator)(object)this;

            if (targetMethod?.Name == nameof(ILocator.WaitForAsync))
            {
                WaitForCallCount++;
                WaitForOptions = (LocatorWaitForOptions)args![0]!;
                return Task.CompletedTask;
            }

            if (targetMethod?.Name == nameof(ILocator.EvaluateAllAsync) && targetMethod.IsGenericMethod)
            {
                EvaluatedExpression = (string)args![0]!;
                EvaluateAllCallCount++;
                return Task.FromResult(OptionValues);
            }

            throw new NotSupportedException($"Unexpected locator member: {targetMethod?.Name}");
        }
    }
}
