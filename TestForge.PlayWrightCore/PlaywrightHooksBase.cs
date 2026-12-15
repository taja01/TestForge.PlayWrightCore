using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Playwright;
using Reqnroll;
using Reqnroll.BoDi;
using TestForge.PlayWrightCore.Config;
using TestForge.PlayWrightCore.Helpers;

namespace TestForge.PlayWrightCore
{
    [Binding]
    public abstract class PlaywrightHooksBase(IObjectContainer objectContainer, ScenarioContext scenarioContext)
    {
        private BrowserManager? _browserManager;
        private IBrowserContext? _context;
        private IPage? _page;
        private CancellationTokenSource? _timeoutCancellationTokenSource;
        private TaskCompletionSource<bool>? _scenarioFinished;
        private Task? _scenarioTimeoutTask;

        private const int DefaultScenarioTimeoutMs = 120000;

        // ── Shared static state ────────────────────────────────────────────
        public static IHost Host { get; protected set; } = null!;
        public static IServiceProvider ServiceProvider { get; protected set; } = null!;
        public static IHostBuilder HostBuilder { get; protected set; } = null!;
        public static string EnvironmentName { get; protected set; } = null!;
        public static bool IsHeadless { get; protected set; }
        public static IConfigurationRoot Configuration { get; protected set; } = null!;

        // ── Test run lifecycle ─────────────────────────────────────────────

        /// <summary>
        /// Runs first (Order = 0). Logs the standard test-run banner.
        /// Derived classes call BasicHostSettings in their own [BeforeTestRun(Order = 1)].
        /// </summary>
        [BeforeTestRun(Order = 0)]
        public static void BeforeTestRunBase()
        {
            TestLogger.Info("========================================");
            TestLogger.Info("Starting Reqnroll Test Run");
            TestLogger.Info("========================================");
        }

        [AfterTestRun]
        public static async Task AfterTestRun()
        {
            TestLogger.Info("Reqnroll Test Run Completed");
            if (Host != null)
            {
                await Host.StopAsync();
                Host.Dispose();
            }
        }

        // ── Host bootstrap ─────────────────────────────────────────────────

        /// <summary>
        /// Call from the derived [BeforeTestRun(Order = 1)].
        /// Pass project-specific service registrations via <paramref name="registerServices"/>.
        /// </summary>
        protected static void BasicHostSettings(
            Action<IServiceCollection, IConfigurationRoot>? registerServices = null)
        {
            HostBuilder = Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder();

            var environmentName = TestContext.Parameters["environment"];
            if (string.IsNullOrWhiteSpace(environmentName))
                environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (string.IsNullOrWhiteSpace(environmentName))
                environmentName = Environment.GetEnvironmentVariable("environment");
            if (string.IsNullOrWhiteSpace(environmentName))
                environmentName = "Development";

            HostBuilder.UseEnvironment(environmentName);

            HostBuilder.ConfigureServices((context, services) =>
            {
                EnvironmentName = context.HostingEnvironment.EnvironmentName;

                Configuration = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                    .AddJsonFile($"appsettings.{environmentName}.json", optional: true, reloadOnChange: true)
                    .AddEnvironmentVariables()
                    .Build();

                registerServices?.Invoke(services, Configuration);
            });

            Host = HostBuilder.Build();
            ServiceProvider = Host.Services;
        }

        // ── Scenario lifecycle ─────────────────────────────────────────────

        [BeforeScenario]
        public async Task BeforeScenario()
        {
            var scenarioTitle = scenarioContext.ScenarioInfo.Title;
            TestLogger.TestStart(scenarioTitle);
            TestLogger.Info($"Scenario: {scenarioTitle}");
            TestLogger.Info($"Tags: {string.Join(", ", scenarioContext.ScenarioInfo.Tags)}");

            var timeoutMs = GetScenarioTimeout();
            _timeoutCancellationTokenSource = new CancellationTokenSource(TimeSpan.FromMilliseconds(timeoutMs));
            _scenarioFinished = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _scenarioTimeoutTask = Task.Delay(Timeout.Infinite, _timeoutCancellationTokenSource.Token);
            TestLogger.Info($"Scenario timeout: {timeoutMs}ms");

            _browserManager = new BrowserManager();
            _context = await _browserManager.CreateContextAsync();
            _page = await _context.NewPageAsync();

            IsHeadless = _browserManager.IsHeadLess();

            var config = PlayWrightConfigurationManager.Instance;
            _page.SetDefaultTimeout(config.PlaywrightSettings.Timeout);
            _page.SetDefaultNavigationTimeout(config.PlaywrightSettings.Timeout);

            _page.Console += (_, msg) => TestLogger.ConsoleMessage(msg.Type, msg.Text);
            _page.PageError += (_, error) => TestLogger.Error($"Page Error: {error}");

            // Core DI registrations
            objectContainer.RegisterInstanceAs(_page);
            objectContainer.RegisterInstanceAs(_context);
            objectContainer.RegisterInstanceAs(new SessionManager(_page));
            objectContainer.RegisterInstanceAs(new MockHelper(_page));
            objectContainer.RegisterInstanceAs(ServiceProvider);

            // Project-specific DI registrations
            RegisterScenarioInstances(objectContainer, _page);
        }

        /// <summary>
        /// Override to register project-specific instances into the Reqnroll DI container.
        /// </summary>
        protected virtual void RegisterScenarioInstances(IObjectContainer container, IPage page) { }

        [AfterScenario]
        public async Task AfterScenario()
        {
            var scenarioTitle = scenarioContext.ScenarioInfo.Title;
            var scenarioFinished = _scenarioFinished;
            var scenarioTimeoutTask = _scenarioTimeoutTask;
            var scenarioTimedOut = false;

            if (scenarioFinished != null && scenarioTimeoutTask != null)
            {
                scenarioFinished.TrySetResult(true);
                scenarioTimedOut = await Task.WhenAny(scenarioTimeoutTask, scenarioFinished.Task) == scenarioTimeoutTask;
            }

            _timeoutCancellationTokenSource?.Cancel();
            _timeoutCancellationTokenSource?.Dispose();

            var isFailed = scenarioContext.TestError != null || scenarioTimedOut;
            var status = isFailed ? "FAILED" : "PASSED";
            var config = PlayWrightConfigurationManager.Instance;
            var pwSettings = config.PlaywrightSettings;
            var reporting = config.ReportingSettings;

            var safeTitle = string.Concat(scenarioTitle
                .Replace(" ", "_")
                .Split(Path.GetInvalidFileNameChars()));
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

            if (scenarioTimedOut)
            {
                TestLogger.Error($"Scenario '{scenarioTitle}' exceeded its timeout.");
            }
            else if (scenarioContext.TestError != null)
            {
                TestLogger.Error($"Scenario failed: {scenarioContext.TestError.Message}");
            }

            try
            {
                // ── 1. SCREENSHOT ──────────────────────────────────────────────
                var takeScreenshot = pwSettings.Screenshot switch
                {
                    "on" => true,
                    "only-on-failure" => isFailed,
                    _ => false
                };

                if (takeScreenshot && _page != null)
                {
                    var screenshotDir = Path.GetFullPath(reporting.ScreenshotFolder);
                    Directory.CreateDirectory(screenshotDir);
                    var screenshotPath = Path.Combine(screenshotDir, $"{safeTitle}_{timestamp}.png");

                    TestLogger.Info($"📸 Saving screenshot to: {screenshotPath}");
                    await _page.ScreenshotAsync(new PageScreenshotOptions { Path = screenshotPath, FullPage = true });
                    TestLogger.Screenshot(screenshotPath);
                    TestLogger.Info($"📸 Screenshot saved successfully → {screenshotPath}");
                }
                else
                {
                    TestLogger.Info($"📸 Screenshot skipped (setting: '{pwSettings.Screenshot}', failed: {isFailed})");
                }

                // ── 2. TRACE ───────────────────────────────────────────────────
                var saveTrace = pwSettings.Trace switch
                {
                    "on" => true,
                    "retain-on-failure" => isFailed,
                    _ => false
                };

                if (_context != null && pwSettings.Trace != "off")
                {
                    string? tracePath = null;
                    if (saveTrace)
                    {
                        var traceDir = Path.GetFullPath(reporting.TracesFolder);
                        Directory.CreateDirectory(traceDir);
                        tracePath = Path.Combine(traceDir, $"{safeTitle}_{timestamp}.zip");
                    }

                    await _context.Tracing.StopAsync(new TracingStopOptions { Path = tracePath });
                    if (tracePath != null)
                    {
                        TestLogger.Artifact("TRACE", tracePath);
                        TestLogger.Info($"Trace saved successfully → {tracePath}");
                    }
                }

                // ── 3. VIDEO ───────────────────────────────────────────────────
                var saveVideo = pwSettings.Video switch
                {
                    "on" => true,
                    "retain-on-failure" => isFailed,
                    _ => false
                };

                if (saveVideo && _page?.Video != null)
                {
                    var rawVideoPath = await _page.Video.PathAsync();
                    var videoDir = Path.GetFullPath(reporting.VideoFolder);
                    Directory.CreateDirectory(videoDir);
                    var finalVideoPath = Path.Combine(videoDir, $"{safeTitle}_{timestamp}.webm");

                    TestLogger.Info($"🎥 Video raw path (Playwright temp): {rawVideoPath}");
                    TestLogger.Info($"🎥 Saving video to: {finalVideoPath}");

                    if (_page != null) { await _page.CloseAsync(); _page = null; }
                    if (_context != null) { await _context.CloseAsync(); await _context.DisposeAsync(); _context = null; }

                    if (File.Exists(rawVideoPath))
                    {
                        File.Move(rawVideoPath, finalVideoPath, overwrite: true);
                        TestLogger.Artifact("VIDEO", finalVideoPath);
                        TestLogger.Info($"🎥 Video saved successfully → {finalVideoPath}");
                    }
                    else
                    {
                        TestLogger.Warning($"🎥 Video file not found at temp path: {rawVideoPath}");
                    }
                }
                else
                {
                    TestLogger.Info($"🎥 Video skipped (setting: '{pwSettings.Video}', failed: {isFailed})");
                }
            }
            catch
            {
                status = "FAILED";
                throw;
            }
            finally
            {
                try
                {
                    if (_page != null) { await _page.CloseAsync(); _page = null; }
                }
                finally
                {
                    try
                    {
                        if (_context != null) await _context.CloseAsync();
                    }
                    finally
                    {
                        try
                        {
                            if (_context != null) await _context.DisposeAsync();
                        }
                        finally
                        {
                            _context = null;
                            try
                            {
                                if (_browserManager != null) await _browserManager.DisposeAsync();
                            }
                            finally
                            {
                                TestLogger.TestEnd(scenarioTitle, status);
                            }
                        }
                    }
                }
            }

            if (scenarioTimedOut)
            {
                throw new TimeoutException($"Scenario '{scenarioTitle}' exceeded its timeout.");
            }
        }

        // ── Helpers ────────────────────────────────────────────────────────

        protected virtual int GetScenarioTimeout() => DefaultScenarioTimeoutMs;
    }
}
