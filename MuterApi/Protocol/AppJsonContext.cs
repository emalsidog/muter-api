using System.Text.Json.Serialization;
using MuterApi.Processes;

namespace MuterApi.Protocol
{
    [JsonSourceGenerationOptions(WriteIndented = false)]
    [JsonSerializable(typeof(ApiResponse))]
    [JsonSerializable(typeof(Dictionary<string, List<ProcessInfo>>))]
    [JsonSerializable(typeof(Dictionary<string, string>))]
    internal partial class AppJsonContext : JsonSerializerContext { }
}
