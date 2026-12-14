using Microsoft.Extensions.Configuration;
using IConfiguration = Microsoft.Extensions.Configuration.IConfiguration;

namespace TestForge.PlayWrightCore.Config
{
    public class PlayWrightConfigurationManager
    {
        private static PlayWrightConfigurationManager? _instance;
        private static readonly object _lock = new();
        private readonly IConfiguration _configuration;

        private PlayWrightConfigurationManager()
        {
            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

            _configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables()
                .Build();
        }

        public static PlayWrightConfigurationManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new PlayWrightConfigurationManager();
                    }
                }
                return _instance;
            }
        }

        public PlaywrightSettings PlaywrightSettings =>
            _configuration.GetSection(nameof(PlaywrightSettings)).Get<PlaywrightSettings>() ?? new PlaywrightSettings();

        public BrowserContextOptions BrowserContextOptions =>
            _configuration.GetSection(nameof(BrowserContextOptions)).Get<BrowserContextOptions>() ?? new BrowserContextOptions();

        public ReportingSettings ReportingSettings =>
            _configuration.GetSection(nameof(ReportingSettings)).Get<ReportingSettings>() ?? new ReportingSettings();

        public string GetValue(string key) => _configuration[key] ?? string.Empty;

        public RoutingSettings RoutingSettings =>
    _configuration.GetSection(nameof(RoutingSettings)).Get<RoutingSettings>() ?? new RoutingSettings();
    }
}
