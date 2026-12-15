namespace TestForge.PlayWrightCore.Models
{
    public class GtmEventDetails
    {
        public required string Event { get; set; }
        public string? Page { get; set; }
        public string? Section { get; set; }
        public string? Error { get; set; }
    }
}
