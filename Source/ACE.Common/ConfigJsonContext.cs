using System.Text.Json.Serialization;

namespace ACE.Common
{
    /// <summary>
    /// Source-generated JSON metadata for Config.js, so that ConfigManager can read it in a trimmed or native AOT app.
    /// </summary>
    [JsonSerializable(typeof(MasterConfiguration))]
    internal partial class ConfigJsonContext : JsonSerializerContext
    {
    }
}
