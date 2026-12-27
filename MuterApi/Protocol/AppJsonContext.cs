using System.Text.Json.Serialization;
using MuterApi.Processes;
using MuterApi.Protocol.Events;

namespace MuterApi.Protocol
{
    [JsonSourceGenerationOptions(WriteIndented = false)]
    [JsonSerializable(typeof(ApiResponse))]
    [JsonSerializable(typeof(ApiEvent))]
    [JsonSerializable(typeof(SessionUpdate))]
    [JsonSerializable(typeof(Dictionary<string, List<ProcessInfo>>))]
    [JsonSerializable(typeof(Dictionary<string, string>))]
    internal partial class AppJsonContext : JsonSerializerContext { }
}
