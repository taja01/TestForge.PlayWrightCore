namespace TestForge.PlayWrightCore.Config
{
    public class RoutingSettings
    {
        public string DefaultLocale { get; set; } = "en-gb";

        public Dictionary<string, Dictionary<string, string>> Routes { get; set; } = [];
    }
}
