using System.Text;
using TestForge.PlayWrightCore.Helpers;
using TestForge.PlayWrightCore.Navigation;

namespace TestForge.PlayWrightCore.Tests;

[TestFixture]
public class TestDataAndRoutingTests
{
    [Test]
    public void TextCleaner_Clean_ReturnsEmptyForEmptyInput()
    {
        Assert.That(TextCleaner.Clean(string.Empty), Is.Empty);
    }

    [Test]
    public void TextCleaner_Clean_HandlesBreakTagCaseAndSentenceSpacing()
    {
        var result = TextCleaner.Clean("First.<BR />Second!Third?");

        Assert.That(result, Is.EqualTo("First. Second! Third?"));
    }

    [Test]
    public void CurrencyFormatter_Format_UsesCodeWhenCurrencyIsUnknown()
    {
        var result = CurrencyFormatter.Format(12.5m, "en-US", "ZZZ");

        Assert.That(result, Is.EqualTo("ZZZ12.50"));
    }

    [Test]
    public void LocalizedRouteManager_GetUrl_RejectsUnknownRoute()
    {
        var routes = new LocalizedRouteManager("https://example.test", new Dictionary<string, Dictionary<string, string>>(), "en-gb");

        Assert.Throws<ArgumentException>(() => routes.GetUrl("UnknownRoute"));
    }

    [Test]
    public void LocalizedRouteManager_GetUrl_RejectsUnsupportedLocale()
    {
        var configuredRoutes = new Dictionary<string, Dictionary<string, string>>
        {
            ["Home"] = new() { ["en-gb"] = "home" }
        };
        var routes = new LocalizedRouteManager("https://example.test", configuredRoutes, "fr-fr");

        var exception = Assert.Throws<ArgumentException>(
            () => routes.GetUrl("Home"));

        Assert.That(exception!.Message, Does.Contain("fr-fr"));
    }

    [Test]
    public void TestFileGenerator_CreatePng_ProducesPngPayload()
    {
        var payload = TestFileGenerator.CreatePng("upload.png");

        Assert.Multiple(() =>
        {
            Assert.That(payload.Name, Is.EqualTo("upload.png"));
            Assert.That(payload.MimeType, Is.EqualTo("image/png"));
            Assert.That(payload.Buffer.Take(8), Is.EqualTo(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        });
    }

    [Test]
    public void TestFileGenerator_CreateJpg_ProducesJpegPayload()
    {
        var payload = TestFileGenerator.CreateJpg();

        Assert.Multiple(() =>
        {
            Assert.That(payload.MimeType, Is.EqualTo("image/jpeg"));
            Assert.That(payload.Buffer.Take(3), Is.EqualTo(new byte[] { 255, 216, 255 }));
        });
    }

    [Test]
    public void TestFileGenerator_CreatePdf_ContainsPdfHeader()
    {
        var payload = TestFileGenerator.CreatePdf();

        Assert.That(Encoding.ASCII.GetString(payload.Buffer), Does.StartWith("%PDF-1.4"));
    }

    [Test]
    public void TestFileGenerator_CreateText_EncodesContentAsUtf8()
    {
        var payload = TestFileGenerator.CreateText("text.txt", "héllo");

        Assert.Multiple(() =>
        {
            Assert.That(payload.Name, Is.EqualTo("text.txt"));
            Assert.That(payload.MimeType, Is.EqualTo("text/plain"));
            Assert.That(Encoding.UTF8.GetString(payload.Buffer), Is.EqualTo("héllo"));
        });
    }
}
