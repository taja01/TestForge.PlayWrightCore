# TestForge.PlayWrightCore

TestForge.PlayWrightCore is a C# support layer around Microsoft Playwright for Reqnroll-based browser tests. It provides shared browser/scenario lifecycle management, configuration, page and element wrappers, and common test helpers. It is intended to keep repeated test infrastructure out of individual automation projects; application-specific routes and page objects remain in the consuming project.

## Requirements

- .NET 10 SDK
- A Playwright-supported browser installed for the test project
- Reqnroll for projects using `PlaywrightHooksBase`

The repository currently targets `net10.0`. The core project is not configured as a NuGet packable project; consume it through a project reference or adapt its packaging for your own distribution.

## Add the project

Add a reference from your automation/test project to `TestForge.PlayWrightCore.csproj`, then restore and build your solution. Install the Playwright browser(s) required by your test project using the Microsoft.Playwright .NET browser installation instructions.

Run the repository test suite from the repository root:

```powershell
dotnet test .\TestForge.PlayWrightCore.slnx
```

## Configuration

`PlayWrightConfigurationManager` loads `appsettings.json` from the process working directory, then the optional environment-specific `appsettings.{Environment}.json`, then environment variables. `appsettings.json` is required. The environment is selected from `ASPNETCORE_ENVIRONMENT` (defaults to `Development`). Use the standard double-underscore convention for nested environment variables, for example `PlaywrightSettings__BrowserType=firefox`.

Example `appsettings.json`:

```json
{
  "PlaywrightSettings": {
	"Headless": true,
	"SlowMo": 0,
	"Timeout": 30000,
	"PageLoadState": "DOMContentLoaded",
	"BrowserType": "chromium",
	"ViewportWidth": 1440,
	"ViewportHeight": 900,
	"Screenshot": "only-on-failure",
	"Video": "retain-on-failure",
	"Trace": "retain-on-failure",
	"BaseUrl": "https://example.test",
	"IgnoreHTTPSErrors": false,
	"AcceptDownloads": true
  },
  "BrowserContextOptions": {
	"Locale": "en-US",
	"TimezoneId": "America/New_York",
	"Permissions": [],
	"ColorScheme": "light"
  },
  "ReportingSettings": {
	"ScreenshotFolder": "test-results/screenshots",
	"VideoFolder": "test-results/videos",
	"TracesFolder": "test-results/traces"
  },
  "RoutingSettings": {
	"DefaultLocale": "en-gb",
	"Routes": {
	  "Home": {
		"en-gb": "home",
		"fr-fr": "accueil"
	  }
	}
  }
}
```

`PageLoadState` accepts Playwright load-state values such as `Load`, `DOMContentLoaded`, and `NetworkIdle`. It defaults to `NetworkIdle` for compatibility; choose a different state when the application has persistent background requests. `BrowserType` supports `chromium`, `firefox`, and `webkit`.

Screenshot, video, and trace modes are `off`, `on`, or `only-on-failure`/`retain-on-failure` as applicable. Tracing and video are recorded during the scenario whenever enabled; retain-on-failure controls whether the artifact is retained at teardown, not whether recording overhead occurs.

## Reqnroll lifecycle integration

Derive a binding class from `PlaywrightHooksBase` and initialize the shared host in a `BeforeTestRun` hook. The base class creates a browser context and page for each scenario, configures page timeouts, registers scenario services, and closes resources during teardown.

```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Reqnroll;
using Reqnroll.BoDi;
using TestForge.PlayWrightCore;

[Binding]
public sealed class TestHooks(
	IObjectContainer objectContainer,
	ScenarioContext scenarioContext)
	: PlaywrightHooksBase(objectContainer, scenarioContext)
{
	[BeforeTestRun(Order = 1)]
	public static void ConfigureHost() => BasicHostSettings((services, configuration) =>
	{
		// Register consuming-project services here.
	});

	protected override int GetScenarioTimeout() => 120_000;

	protected override void RegisterScenarioInstances(IObjectContainer container, IPage page)
	{
		// Register page objects or other scenario-scoped services here.
	}
}
```

The base hooks register `IPage`, `IBrowserContext`, `SessionManager`, `MockHelper`, and the host `IServiceProvider` in Reqnroll's scenario container. The scenario timeout is reported during teardown; it does not forcibly interrupt active step code.

## Page objects and elements

`BasePage` exposes the scenario's `IPage`, `IBrowserContext`, and a configured `LocalizedRouteManager` to derived page classes:

```csharp
using Microsoft.Playwright;
using TestForge.PlayWrightCore.Elements;

public sealed class HomePage(IPage page) : BasePage(page)
{
	public WebElement Heading => new(Page.GetByRole(AriaRole.Heading), "Home heading");

	public override async Task NavigateAsync() =>
		await Page.GotoAsync(RouteManager.GetUrl("Home"));
}
```

`WebElement`, `InputWebElement`, and `SelectWebElement` build on `AbstractWebElementContainer`, which provides locator actions, text/attribute reads, waits, and Playwright assertions. `SelectWebElement` provides selection by value or label and a batched option-value read.

`ElementList<T>` wraps repeated locators:

```csharp
var links = new ElementList<WebElement>(
	page.Locator("nav a"),
	locator => new WebElement(locator, "navigation link"));

var count = await links.CountAsync();
var labels = await links.GetAllTextContentsAsync();
var firstMatchingLink = await links.FindAsync(async link =>
	await link.GetTextContentAsync() == "Products");
```

Lists are live by default. Pass `cacheItems: true` to opt into a wrapper snapshot; call `Refresh()` to discard it. Predicate and action operations preserve item order and run sequentially.

## Helpers

- **`MockHelper`** registers API response, empty response, failure, and request-header mocks, and can remove mocks. Its convenience URL patterns are wrapped as Playwright globs; pass a URL fragment/pattern appropriate to that matching behavior.
- **`SessionManager`** saves/loads Playwright storage state and offers cookie, local-storage, and session-storage helpers. Storage-state restore covers cookies and localStorage; the helper does not persist sessionStorage as part of Playwright storage state.
- **`GtmHelper`** clears, reads, filters, and validates `window.dataLayer` events. Named-event queries filter in the browser before returning matching entries.
- **`LocalizedRouteManager`** builds URLs using the configured base URL, locale, and route map. Route keys and localized paths are consumer-defined in `RoutingSettings:Routes`.

## Artifacts and cleanup

`PlaywrightHooksBase` applies screenshot, video, and trace settings during scenario teardown. Artifact output folders are configurable under `ReportingSettings`. Browser contexts and the browser are closed during teardown even when artifact handling fails.

## Tests

The NUnit test project is `TestForge.PlayWrightCore.Tests`. Run only that project with:

```powershell
dotnet test .\TestForge.PlayWrightCore.Tests\TestForge.PlayWrightCore.Tests.csproj
```
