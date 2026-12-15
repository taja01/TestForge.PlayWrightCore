using TestForge.PlayWrightCore.Helpers;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class TemplateStringBuilderTests
{
    [Test]
    public void Build_ReplacesPlaceholdersInOrder()
    {
        var result = new TemplateStringBuilder("Hello {name}, age {age}")
            .Replace("Mira")
            .Replace("31")
            .Build();

        Assert.That(result, Is.EqualTo("Hello Mira, age 31"));
    }

    [Test]
    public void Build_ReplacesRepeatedPlaceholderOneAtATime()
    {
        var result = new TemplateStringBuilder("{value} then {value}")
            .Replace("first")
            .Replace("second")
            .Build();

        Assert.That(result, Is.EqualTo("first then second"));
    }

    [Test]
    public void Build_ThrowsWhenMoreValuesThanPlaceholdersAreProvided()
    {
        var builder = new TemplateStringBuilder("{value}").Replace("one");

        Assert.Throws<InvalidOperationException>(() => builder.Replace("two"));
    }

    [Test]
    public void Build_CleansHtmlWhenRequestedBeforeReplacing()
    {
        var result = new TemplateStringBuilder("<b>Hello {name}</b>", clenBefore: true)
            .Replace("Mira")
            .Build();

        Assert.That(result, Is.EqualTo("Hello Mira"));
    }
}
