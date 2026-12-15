using System.Text.Json;
using System.Text.Json.Serialization;

namespace TestForge.PlayWrightCore.Models
{
    /// <summary>
    /// Represents a GTM DataLayer event
    /// </summary>
    public class DataLayerEvent
    {
        [JsonPropertyName("event")]
        public string Event { get; set; } = string.Empty;

        public Dictionary<string, JsonElement> AdditionalData { get; internal set; } = [];
    }
}
