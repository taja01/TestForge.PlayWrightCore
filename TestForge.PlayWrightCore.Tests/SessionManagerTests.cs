using System.Reflection;
using System.Text.Json;
using Microsoft.Playwright;
using TestForge.PlayWrightCore.Helpers;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class SessionManagerTests
{
    [Test]
    public async Task SetLocalStorageAsync_PassesKeyAndValueAsEvaluationData()
    {
        var page = EvaluationPageProxy.Create(out var state);
        var sessionManager = new SessionManager(page);
        const string key = "user'key";
        const string value = "value with 'quotes' and \"double quotes\"";

        await sessionManager.SetLocalStorageAsync(key, value);

        Assert.Multiple(() =>
        {
            Assert.That(state.Expression, Is.EqualTo("([key, value]) => window.localStorage.setItem(key, value)"));
            Assert.That(state.Argument, Is.EqualTo(new[] { key, value }));
        });
    }

    [Test]
    public async Task SetSessionStorageAsync_PassesKeyAndValueAsEvaluationData()
    {
        var page = EvaluationPageProxy.Create(out var state);
        var sessionManager = new SessionManager(page);
        const string key = "session'key";
        const string value = "value with \\ and ' quotes";

        await sessionManager.SetSessionStorageAsync(key, value);

        Assert.Multiple(() =>
        {
            Assert.That(state.Expression, Is.EqualTo("([key, value]) => window.sessionStorage.setItem(key, value)"));
            Assert.That(state.Argument, Is.EqualTo(new[] { key, value }));
        });
    }

    public class EvaluationPageProxy : DispatchProxy
    {
        public string? Expression { get; private set; }
        public object? Argument { get; private set; }

        public static IPage Create(out EvaluationPageProxy state)
        {
            var page = Create<IPage, EvaluationPageProxy>();
            state = (EvaluationPageProxy)(object)page;
            return page;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(IPage.EvaluateAsync))
            {
                Expression = (string)args![0]!;
                Argument = args[1];
                return Task.FromResult<JsonElement?>(null);
            }

            throw new NotSupportedException($"Unexpected page member: {targetMethod?.Name}");
        }
    }
}
